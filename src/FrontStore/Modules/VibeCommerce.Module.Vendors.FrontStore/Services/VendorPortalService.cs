using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Shipments.Models;
using VibeCommerce.Module.Shipments.Services;

namespace VibeCommerce.Module.Vendors.FrontStore.Services;

/// <summary>
/// The vendor portal (FrontStoreWeb /vendor, Store API store/v1/vendor): read-only views of one vendor's data (its sub-orders,
/// products, warehouses' stock and shipments). The vendor is always the signed-in user's own (<see cref="GetProfile"/>), never
/// taken from the request, and every call checks again that the account and the vendor are active.
/// </summary>
public interface IVendorPortalService
{
    Task<Result<VendorProfile>> GetProfile(long userId);

    Task<Result<VendorDashboard>> GetDashboard(long userId);

    Task<Result<PortalPage<VendorOrderItem>>> GetOrders(long userId, VendorListQuery query);

    Task<Result<VendorOrderDetail>> GetOrder(long userId, long orderId);

    Task<Result<PortalPage<VendorProductItem>>> GetProducts(long userId, VendorListQuery query);

    Task<Result<IList<VendorWarehouse>>> GetWarehouses(long userId);

    Task<Result<PortalPage<VendorStockItem>>> GetStock(long userId, VendorListQuery query);

    Task<Result<PortalPage<VendorShipmentItem>>> GetShipments(long userId, VendorListQuery query);
}

public class VendorPortalService(
    IRepository<User> userRepository,
    IRepository<Vendor> vendorRepository,
    IRepository<Order> orderRepository,
    IRepository<Product> productRepository,
    IRepository<Stock> stockRepository,
    IRepository<Warehouse> warehouseRepository,
    IRepository<Shipment> shipmentRepository,
    IShippingCarrierRegistry carriers,
    IMediaService mediaService) : IVendorPortalService
{
    public const int MaxPageSize = 100;

    /// <summary>Orders that are not sales (left out of the dashboard figures).</summary>
    private static readonly OrderStatus[] NotSales = [OrderStatus.Canceled, OrderStatus.Refunded, OrderStatus.PaymentFailed];

    private static readonly OrderStatus[] Open =
        [OrderStatus.New, OrderStatus.OnHold, OrderStatus.PendingPayment, OrderStatus.PaymentReceived, OrderStatus.Invoiced, OrderStatus.Shipping];

    private readonly IRepository<User> _userRepository = userRepository;
    private readonly IRepository<Vendor> _vendorRepository = vendorRepository;
    private readonly IRepository<Order> _orderRepository = orderRepository;
    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IRepository<Stock> _stockRepository = stockRepository;
    private readonly IRepository<Warehouse> _warehouseRepository = warehouseRepository;
    private readonly IRepository<Shipment> _shipmentRepository = shipmentRepository;
    private readonly IShippingCarrierRegistry _carriers = carriers;
    private readonly IMediaService _mediaService = mediaService;

    public async Task<Result<VendorProfile>> GetProfile(long userId)
    {
        var profile = await _userRepository.Query()
            .Where(x => x.Id == userId && x.AccountType == AccountType.Vendor && x.IsActive && !x.IsDeleted && x.VendorId != null)
            .Join(_vendorRepository.Query().Where(v => v.IsActive && !v.IsDeleted), u => u.VendorId, v => v.Id,
                (u, v) => new VendorProfile(v.Id, v.Name, v.Email, v.Description, v.Slug, u.FullName, u.Email))
            .FirstOrDefaultAsync();
        return profile == null ? Result.Fail<VendorProfile>(VendorPortalErrors.NotVendor) : Result.Ok(profile);
    }

    public async Task<Result<VendorDashboard>> GetDashboard(long userId)
    {
        if (await VendorOf(userId) is not { } vendorId)
        {
            return Result.Fail<VendorDashboard>(VendorPortalErrors.NotVendor);
        }

        var since = DateTimeOffset.UtcNow.AddDays(-30);
        var orders = Orders(vendorId);
        var sales = orders.Where(x => x.CreatedOn >= since && !NotSales.Contains(x.OrderStatus));
        var products = Products(vendorId);
        var recent = await orders.OrderByDescending(x => x.CreatedOn).Take(5).Select(OrderRow()).ToListAsync();
        return Result.Ok(new VendorDashboard(
            await sales.SumAsync(x => (decimal?)x.OrderTotal) ?? 0,
            await sales.CountAsync(),
            await orders.CountAsync(x => Open.Contains(x.OrderStatus)),
            await products.CountAsync(),
            await products.CountAsync(x => x.IsPublished),
            await Stocks(vendorId).CountAsync(x => x.MinQuantity > 0 && x.Quantity - x.ReservedQuantity <= x.MinQuantity),
            await Shipments(vendorId).CountAsync(x => !ShipmentStatuses.Final.Contains(x.Status)),
            [.. recent.Select(ToItem)]));
    }

    public async Task<Result<PortalPage<VendorOrderItem>>> GetOrders(long userId, VendorListQuery query)
    {
        if (await VendorOf(userId) is not { } vendorId)
        {
            return Result.Fail<PortalPage<VendorOrderItem>>(VendorPortalErrors.NotVendor);
        }

        query ??= new VendorListQuery();
        var orders = Orders(vendorId);
        if (query.Status is { } status && Enum.IsDefined(typeof(OrderStatus), status))
        {
            orders = orders.Where(x => x.OrderStatus == (OrderStatus)status);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().TrimStart('#');
            if (long.TryParse(term, out var number))
            {
                orders = orders.Where(x => x.Id == number || x.ParentId == number);
            }
            else
            {
                var byName = orders.WhereContainsText(x => x.ShippingAddress.ContactName, term).Select(x => x.Id);
                orders = orders.Where(x => byName.Contains(x.Id));
            }
        }

        var (page, size) = Paging(query);
        var total = await orders.CountAsync();
        var rows = await orders.OrderByDescending(x => x.CreatedOn).ThenByDescending(x => x.Id).Skip((page - 1) * size).Take(size).Select(OrderRow()).ToListAsync();
        return Result.Ok(new PortalPage<VendorOrderItem>([.. rows.Select(ToItem)], page, size, total));
    }

    public async Task<Result<VendorOrderDetail>> GetOrder(long userId, long orderId)
    {
        if (await VendorOf(userId) is not { } vendorId)
        {
            return Result.Fail<VendorOrderDetail>(VendorPortalErrors.NotVendor);
        }

        var order = await Orders(vendorId)
            .Include(x => x.OrderItems).ThenInclude(x => x.Product)
            .Include(x => x.ShippingAddress).ThenInclude(x => x.District)
            .Include(x => x.ShippingAddress).ThenInclude(x => x.StateOrProvince)
            .Include(x => x.Customer)
            .Include(x => x.Parent)
            .FirstOrDefaultAsync(x => x.Id == orderId);
        if (order == null)
        {
            return Result.Fail<VendorOrderDetail>(ResultErrors.NotFound);
        }

        var shipments = await Shipments(vendorId).Where(x => x.OrderId == order.Id).OrderBy(x => x.Id).Select(ShipmentRow()).ToListAsync();
        var address = order.ShippingAddress;
        return Result.Ok(new VendorOrderDetail
        {
            Id = order.Id,
            ParentId = order.ParentId,
            CreatedOn = order.CreatedOn,
            Status = (int)order.OrderStatus,
            StatusName = order.OrderStatus.ToString(),
            CustomerName = order.Customer?.FullName,
            ShippingName = address?.ContactName,
            ShippingPhone = address?.Phone,
            ShippingAddress = address == null ? null : string.Join(", ", new[] { address.AddressLine1, address.AddressLine2, address.District?.Name, address.StateOrProvince?.Name }
                .Where(x => !string.IsNullOrWhiteSpace(x))),
            // The customer's order holds the shipping and payment choice; a vendor order only its own lines.
            ShippingMethod = order.ShippingMethod ?? order.Parent?.ShippingMethod,
            PaymentMethod = order.PaymentMethod ?? order.Parent?.PaymentMethod,
            OrderNote = order.OrderNote ?? order.Parent?.OrderNote,
            SubTotal = order.SubTotal,
            TaxAmount = order.TaxAmount,
            DiscountAmount = order.DiscountAmount,
            ShippingFeeAmount = order.ShippingFeeAmount,
            OrderTotal = order.OrderTotal,
            Items = [.. order.OrderItems.Select(i => new VendorOrderLine(i.ProductId, i.Product?.Name, i.Product?.Sku, i.ProductPrice, i.Quantity, i.TaxAmount, i.DiscountAmount,
                i.ProductPrice * i.Quantity + i.TaxAmount - i.DiscountAmount))],
            Shipments = [.. shipments.Select(ToShipment)]
        });
    }

    public async Task<Result<PortalPage<VendorProductItem>>> GetProducts(long userId, VendorListQuery query)
    {
        if (await VendorOf(userId) is not { } vendorId)
        {
            return Result.Fail<PortalPage<VendorProductItem>>(VendorPortalErrors.NotVendor);
        }

        query ??= new VendorListQuery();
        var products = Products(vendorId).Where(x => x.IsVisibleIndividually);
        products = Search(products, query.Search);
        var (page, size) = Paging(query);
        var total = await products.CountAsync();
        var rows = await products.OrderBy(x => x.Name).ThenBy(x => x.Id).Skip((page - 1) * size).Take(size)
            .Select(x => new { x.Id, x.Name, x.Sku, x.ThumbnailImage, x.Price, x.SpecialPrice, x.SpecialPriceStart, x.SpecialPriceEnd, x.IsPublished, x.HasOptions, x.StockQuantity, x.StockTrackingIsEnabled, x.Slug })
            .ToListAsync();
        var now = DateTimeOffset.UtcNow;
        return Result.Ok(new PortalPage<VendorProductItem>([.. rows.Select(x => new VendorProductItem(x.Id, x.Name, x.Sku, _mediaService.GetThumbnailUrl(x.ThumbnailImage), x.Price,
            x.SpecialPrice is { } special && (x.SpecialPriceStart == null || x.SpecialPriceStart <= now) && (x.SpecialPriceEnd == null || x.SpecialPriceEnd >= now) ? special : null,
            x.IsPublished, x.HasOptions, x.StockQuantity, x.StockTrackingIsEnabled, x.Slug))], page, size, total));
    }

    public async Task<Result<IList<VendorWarehouse>>> GetWarehouses(long userId)
    {
        if (await VendorOf(userId) is not { } vendorId)
        {
            return Result.Fail<IList<VendorWarehouse>>(VendorPortalErrors.NotVendor);
        }

        return Result.Ok<IList<VendorWarehouse>>(await _warehouseRepository.Query().Where(x => x.VendorId == vendorId).OrderBy(x => x.Name)
            .Select(x => new VendorWarehouse(x.Id, x.Name, x.Code, x.IsActive)).ToListAsync());
    }

    public async Task<Result<PortalPage<VendorStockItem>>> GetStock(long userId, VendorListQuery query)
    {
        if (await VendorOf(userId) is not { } vendorId)
        {
            return Result.Fail<PortalPage<VendorStockItem>>(VendorPortalErrors.NotVendor);
        }

        query ??= new VendorListQuery();
        var stocks = Stocks(vendorId);
        if (query.WarehouseId is { } warehouseId)
        {
            stocks = stocks.Where(x => x.WarehouseId == warehouseId);
        }

        if (query.LowOnly)
        {
            stocks = stocks.Where(x => x.MinQuantity > 0 && x.Quantity - x.ReservedQuantity <= x.MinQuantity);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var ids = Search(_productRepository.Query(), query.Search).Select(x => x.Id);
            stocks = stocks.Where(x => ids.Contains(x.ProductId));
        }

        var (page, size) = Paging(query);
        var total = await stocks.CountAsync();
        var rows = await stocks.OrderBy(x => x.Product.Name).ThenBy(x => x.Warehouse.Name).ThenBy(x => x.Id).Skip((page - 1) * size).Take(size)
            .Select(x => new VendorStockItem(x.ProductId, x.Product.Name, x.Product.Sku, x.WarehouseId, x.Warehouse.Name, x.Quantity, x.ReservedQuantity,
                x.Quantity - x.ReservedQuantity, x.MinQuantity, x.MinQuantity > 0 && x.Quantity - x.ReservedQuantity <= x.MinQuantity))
            .ToListAsync();
        return Result.Ok(new PortalPage<VendorStockItem>(rows, page, size, total));
    }

    public async Task<Result<PortalPage<VendorShipmentItem>>> GetShipments(long userId, VendorListQuery query)
    {
        if (await VendorOf(userId) is not { } vendorId)
        {
            return Result.Fail<PortalPage<VendorShipmentItem>>(VendorPortalErrors.NotVendor);
        }

        query ??= new VendorListQuery();
        var shipments = Shipments(vendorId);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().TrimStart('#');
            shipments = long.TryParse(term, out var number)
                ? shipments.Where(x => x.Id == number || x.OrderId == number || x.TrackingNumber == term)
                : shipments.Where(x => x.TrackingNumber == term);
        }

        var (page, size) = Paging(query);
        var total = await shipments.CountAsync();
        var rows = await shipments.OrderByDescending(x => x.CreatedOn).ThenByDescending(x => x.Id).Skip((page - 1) * size).Take(size).Select(ShipmentRow()).ToListAsync();
        return Result.Ok(new PortalPage<VendorShipmentItem>([.. rows.Select(ToShipment)], page, size, total));
    }

    /// <summary>The vendor of an active vendor user, when the vendor is active too.</summary>
    private async Task<long?> VendorOf(long userId) => (await GetProfile(userId)).Value?.VendorId;

    private IQueryable<Order> Orders(long vendorId) => _orderRepository.Query().Where(x => x.VendorId == vendorId);

    private IQueryable<Product> Products(long vendorId) => _productRepository.Query().Where(x => x.VendorId == vendorId && !x.IsDeleted);

    /// <summary>Stock of the vendor's products in the vendor's warehouses (a product moved to another seller drops out).</summary>
    private IQueryable<Stock> Stocks(long vendorId) => _stockRepository.Query().Where(x => x.Warehouse.VendorId == vendorId && x.Product.VendorId == vendorId);

    /// <summary>Shipments of the vendor's orders (or sent from its warehouses).</summary>
    private IQueryable<Shipment> Shipments(long vendorId) =>
        _shipmentRepository.Query().Where(x => x.VendorId == vendorId || x.Order.VendorId == vendorId || x.Warehouse.VendorId == vendorId);

    private static IQueryable<Product> Search(IQueryable<Product> products, string search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return products;
        }

        var term = search.Trim();
        var byName = products.WhereContainsText(x => x.Name, term).Select(x => x.Id);
        var bySku = products.WhereContainsText(x => x.Sku, term).Select(x => x.Id);
        return products.Where(x => byName.Contains(x.Id) || bySku.Contains(x.Id));
    }

    private static (int Page, int Size) Paging(VendorListQuery query) =>
        (Math.Max(1, query.Page), Math.Clamp(query.PageSize, 1, MaxPageSize));

    private sealed record OrderRowData(long Id, long? ParentId, DateTimeOffset CreatedOn, OrderStatus Status, string CustomerName, int Quantity, decimal OrderTotal);

    private static System.Linq.Expressions.Expression<Func<Order, OrderRowData>> OrderRow() =>
        x => new OrderRowData(x.Id, x.ParentId, x.CreatedOn, x.OrderStatus, x.ShippingAddress.ContactName ?? x.Customer.FullName, x.OrderItems.Sum(i => i.Quantity), x.OrderTotal);

    private static VendorOrderItem ToItem(OrderRowData x) =>
        new(x.Id, x.ParentId, x.CreatedOn, (int)x.Status, x.Status.ToString(), x.CustomerName, x.Quantity, x.OrderTotal);

    private sealed record ShipmentRowData(long Id, long OrderId, string CarrierId, string ServiceName, string TrackingNumber, ShipmentStatus Status, DateTimeOffset CreatedOn,
        DateTimeOffset? DeliveredOn, decimal CodAmount, string WarehouseName);

    private static System.Linq.Expressions.Expression<Func<Shipment, ShipmentRowData>> ShipmentRow() =>
        x => new ShipmentRowData(x.Id, x.OrderId, x.CarrierId, x.ServiceName, x.TrackingNumber, x.Status, x.CreatedOn, x.DeliveredOn, x.CodAmount, x.Warehouse.Name);

    private VendorShipmentItem ToShipment(ShipmentRowData x) =>
        new(x.Id, x.OrderId, x.ServiceName ?? _carriers.Find(x.CarrierId)?.Name ?? x.CarrierId, x.TrackingNumber, (int)x.Status, ShipmentStatuses.Key(x.Status),
            x.CreatedOn, x.DeliveredOn, x.CodAmount, x.WarehouseName);
}
