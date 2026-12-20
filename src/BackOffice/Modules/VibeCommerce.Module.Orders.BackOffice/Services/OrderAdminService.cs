using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Infrastructure.Helpers;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Infrastructure.Templates;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Checkouts.Models;
using VibeCommerce.Module.Checkouts.Services;
using VibeCommerce.Module.Checkouts.ViewModels;
using VibeCommerce.Module.Core.BackOffice.Security;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.BackOffice.ViewModels;
using VibeCommerce.Module.Orders.Events;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;
using VibeCommerce.Module.Orders.Templates;
using VibeCommerce.Module.Orders.ViewModels;
using VibeCommerce.Module.Payments.Models;
using VibeCommerce.Module.Pricing.Services;
using VibeCommerce.Module.Shipments.Models;

namespace VibeCommerce.Module.Orders.BackOffice.Services;

/// <summary>Orders of the back office: lists, detail, status changes, CSV exports. Vendors only see their own orders.</summary>
public interface IOrderAdminService
{
    /// <summary>The latest orders (optionally with a status), 1–100, default 5.</summary>
    Task<IList<RecentOrder>> GetRecent(int status, int count);

    Task<SmartTableResult<OrderGridItem>> GetGrid(SmartTableParam param);

    /// <summary>Payment methods that appear on orders (options of the "Thanh toán" filter).</summary>
    Task<IList<string>> GetPaymentMethods();

    Task<Result<OrderDetailVm>> Get(long id);

    /// <summary>Changes the status and publishes <see cref="OrderChanged"/> (order history, emails, stock…).</summary>
    Task<Result> ChangeStatus(long id, OrderStatusForm model);

    IList<OrderStatusOption> GetStatuses();

    Task<IList<OrderHistoryItem>> GetHistory(long orderId);

    /// <summary>The orders matching the grid filter as CSV (UTF-8 with a BOM for Excel).</summary>
    Task<byte[]> ExportOrders(SmartTableParam param);

    /// <summary>The order lines of the orders matching the grid filter as CSV.</summary>
    Task<byte[]> ExportOrderLines(SmartTableParam param);

    /// <summary>The invoice of an order as a PDF.</summary>
    Task<Result<byte[]>> RenderInvoice(long id, CancellationToken cancellationToken);

    /// <summary>Stock held / taken out for the order and its stock ledger rows.</summary>
    Task<Result<OrderStockInfo>> GetStock(long id);
}

public class OrderAdminService(
    IRepository<Order> orderRepository,
    IRepository<OrderItem> orderItemRepository,
    IRepository<OrderHistory> orderHistoryRepository,
    IRepository<Payment> paymentRepository,
    IRepository<ShipmentItem> shipmentItemRepository,
    IBackOfficeContext backOffice,
    IDomainEventPublisher events,
    ICurrencyService currencyService,
    IMediaService mediaService,
    ITemplateRenderer templateRenderer,
    IPdfConverter pdfConverter,
    IRewardPointsService rewardPointsService,
    IGiftCardService giftCardService,
    IRepository<AffiliateCommission> commissionRepository,
    IOrderStockService orderStock) : IOrderAdminService
{
    private readonly IOrderStockService _orderStock = orderStock;
    private readonly IRepository<AffiliateCommission> _commissionRepository = commissionRepository;
    private readonly IRepository<Order> _orderRepository = orderRepository;
    private readonly IRepository<OrderItem> _orderItemRepository = orderItemRepository;
    private readonly IRepository<OrderHistory> _orderHistoryRepository = orderHistoryRepository;
    private readonly IRepository<Payment> _paymentRepository = paymentRepository;
    private readonly IRepository<ShipmentItem> _shipmentItemRepository = shipmentItemRepository;
    private readonly IBackOfficeContext _backOffice = backOffice;
    private readonly IDomainEventPublisher _events = events;
    private readonly ICurrencyService _currencyService = currencyService;
    private readonly IMediaService _mediaService = mediaService;
    private readonly ITemplateRenderer _templateRenderer = templateRenderer;
    private readonly IPdfConverter _pdfConverter = pdfConverter;
    private readonly IRewardPointsService _rewardPointsService = rewardPointsService;
    private readonly IGiftCardService _giftCardService = giftCardService;

    public async Task<IList<RecentOrder>> GetRecent(int status, int count)
    {
        if (count <= 0 || count > 100)
        {
            count = 5;
        }

        var query = await VisibleOrders();
        var orderStatus = (OrderStatus)status;
        if (orderStatus != 0)
        {
            query = query.Where(x => x.OrderStatus == orderStatus);
        }

        var orders = await query.OrderByDescending(x => x.CreatedOn)
            .Take(count)
            .Select(x => new { x.Id, CustomerName = x.Customer.FullName, x.OrderTotal, x.OrderStatus, x.CreatedOn })
            .ToListAsync();
        return [.. orders.Select(x => new RecentOrder(x.Id, x.CustomerName, x.OrderTotal, _currencyService.FormatCurrency(x.OrderTotal), x.OrderStatus.ToString(), x.CreatedOn))];
    }

    public async Task<SmartTableResult<OrderGridItem>> GetGrid(SmartTableParam param)
    {
        var query = ApplyFilter(await VisibleOrders(), param.ReadFilter<OrderGridFilter>());

        // Paid amount and shipped quantity are subqueries of the same SQL statement (Medusa-style
        // payment / fulfillment columns without one query per row).
        var payments = _paymentRepository.Query();
        var shipmentItems = _shipmentItemRepository.Query()
            .Where(s => s.Shipment.Status != ShipmentStatus.Cancelled && s.Shipment.Status != ShipmentStatus.Returned);
        var result = query.ToSmartTableResult(
            param,
            order => new OrderGridItem
            {
                Id = order.Id,
                CustomerName = order.Customer.FullName,
                CustomerEmail = order.Customer.Email,
                OrderTotal = order.OrderTotal,
                OrderStatus = order.OrderStatus.ToString(),
                PaymentMethod = order.PaymentMethod,
                PaidAmount = payments.Where(p => p.OrderId == order.Id && p.Status == PaymentStatus.Succeeded).Sum(p => (decimal?)p.Amount) ?? 0,
                OrderedQuantity = order.OrderItems.Sum(i => i.Quantity),
                ShippedQuantity = shipmentItems.Where(s => s.Shipment.OrderId == order.Id).Sum(s => (int?)s.Quantity) ?? 0,
                ShipTo = order.ShippingAddress.StateOrProvince.Name,
                IsPos = order.SalesChannel == SalesChannel.Pos,
                CreatedOn = order.CreatedOn
            });

        result.Items = [.. result.Items.Select(x => x with { OrderTotalString = _currencyService.FormatCurrency(x.OrderTotal) })];
        return result;
    }

    public async Task<IList<string>> GetPaymentMethods() =>
        await _orderRepository.Query()
            .Where(x => x.PaymentMethod != null && x.PaymentMethod != "")
            .Select(x => x.PaymentMethod)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync();

    public async Task<Result<OrderDetailVm>> Get(long id)
    {
        var order = await _orderRepository.Query()
            .Include(x => x.ShippingAddress).ThenInclude(x => x.District)
            .Include(x => x.ShippingAddress).ThenInclude(x => x.StateOrProvince)
            .Include(x => x.ShippingAddress).ThenInclude(x => x.Country)
            .Include(x => x.BillingAddress).ThenInclude(x => x.District)
            .Include(x => x.BillingAddress).ThenInclude(x => x.StateOrProvince)
            .Include(x => x.BillingAddress).ThenInclude(x => x.Country)
            .Include(x => x.OrderItems).ThenInclude(x => x.Product).ThenInclude(x => x.ThumbnailImage)
            .Include(x => x.OrderItems).ThenInclude(x => x.Product).ThenInclude(x => x.OptionCombinations).ThenInclude(x => x.Option)
            .Include(x => x.Customer)
            .Include(x => x.Affiliate).ThenInclude(x => x.Address)
            .FirstOrDefaultAsync(x => x.Id == id);

        var access = await CheckAccess(order);
        if (!access.Success)
        {
            return Result.Fail<OrderDetailVm>(access.Error);
        }

        // The affiliate commission is shown to staff who may see affiliates.
        var commission = await _backOffice.Can(Permissions.AffiliatesView)
            ? await _commissionRepository.Query().Where(x => x.OrderId == order.Id).Select(x => new { x.Amount, x.Status }).FirstOrDefaultAsync()
            : null;
        var model = new OrderDetailVm(_currencyService)
        {
            Id = order.Id,
            AffiliateCommissionAmount = commission?.Amount,
            AffiliateCommissionStatus = commission == null ? null : (int)commission.Status,
            IsMasterOrder = order.IsMasterOrder,
            IsPos = order.SalesChannel == SalesChannel.Pos,
            CreatedOn = order.CreatedOn,
            OrderStatus = (int)order.OrderStatus,
            OrderStatusString = order.OrderStatus.ToString(),
            CustomerId = order.CustomerId,
            CustomerName = order.Customer.FullName,
            CustomerEmail = order.Customer.Email,
            CustomerPhone = order.Customer.PhoneNumber,
            AffiliateId = order.AffiliateId,
            AffiliateName = order.Affiliate?.Address?.ContactName,
            CouponCode = order.CouponCode,
            ShippingMethod = order.ShippingMethod,
            PaymentMethod = order.PaymentMethod,
            PaymentFeeAmount = order.PaymentFeeAmount,
            ServiceChargeAmount = order.ServiceChargeAmount,
            Subtotal = order.SubTotal,
            DiscountAmount = order.DiscountAmount,
            SubTotalWithDiscount = order.SubTotalWithDiscount,
            TaxAmount = order.TaxAmount,
            ShippingAmount = order.ShippingFeeAmount,
            OrderTotal = order.OrderTotal,
            OrderNote = order.OrderNote,
            ShippingAddress = ToAddressVm(order.ShippingAddress),
            BillingAddress = ToAddressVm(order.BillingAddress),
            OrderItems = [.. order.OrderItems.Select(x => new OrderItemVm(_currencyService)
            {
                Id = x.Id,
                ProductId = x.Product.Id,
                ProductName = x.Product.Name,
                ProductImage = _mediaService.GetThumbnailUrl(x.Product.ThumbnailImage),
                ProductPrice = x.ProductPrice,
                Quantity = x.Quantity,
                DiscountAmount = x.DiscountAmount,
                TaxAmount = x.TaxAmount,
                TaxPercent = x.TaxPercent,
                GiftCard = GiftCardInfo.Parse(x.GiftCardInfo),
                VariationOptions = OrderItemVm.GetVariationOption(x.Product)
            })]
        };

        model.GiftCardAmount = order.GiftCardAmount;
        model.UsedGiftCards = [.. (await _giftCardService.ForOrder(order.Id))
            .Select(x => new OrderGiftCardUsageVm(x.GiftCardId, x.Code, x.UsedAmount, _currencyService.FormatCurrency(x.UsedAmount), x.Returned))];
        model.PurchasedGiftCards = [.. (await _giftCardService.PurchasedWithOrder(order.Id))
            .Select(x => new OrderPurchasedGiftCardVm(x.Id, x.Type, x.Code, x.Amount, _currencyService.FormatCurrency(x.Amount), x.RemainingAmount,
                x.IsActivated, x.RecipientName, x.RecipientEmail, x.IsRecipientNotified))];

        var points = await _rewardPointsService.ForOrder(order.Id);
        model.RedeemedRewardPoints = order.RedeemedRewardPoints;
        model.RedeemedRewardPointsAmount = order.RedeemedRewardPointsAmount;
        model.EarnedRewardPoints = points.Earned;
        model.EarnedRewardPointsActivatedOn = points.EarnedActivatedOn > DateTimeOffset.UtcNow ? points.EarnedActivatedOn : null;
        model.EarnedRewardPointsReversed = points.EarnedReversed;
        model.RedeemedRewardPointsReturned = points.RedeemedReturned;

        if (order.IsMasterOrder)
        {
            model.SubOrderIds = [.. await _orderRepository.Query().Where(x => x.ParentId == order.Id).Select(x => x.Id).ToListAsync()];
        }

        await _events.Publish(new OrderDetailGot { OrderDetailVm = model });
        return Result.Ok(model);
    }

    public async Task<Result> ChangeStatus(long id, OrderStatusForm model)
    {
        var order = await _orderRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        var access = await CheckAccess(order);
        if (!access.Success)
        {
            return access;
        }

        if (!Enum.IsDefined(typeof(OrderStatus), model.StatusId))
        {
            return Result.Fail("unsupported order status");
        }

        var oldStatus = order.OrderStatus;
        order.OrderStatus = (OrderStatus)model.StatusId;
        await _orderRepository.SaveChangesAsync();

        await _events.Publish(new OrderChanged
        {
            OrderId = order.Id,
            OldStatus = oldStatus,
            NewStatus = order.OrderStatus,
            Order = order,
            UserId = (await _backOffice.GetUser()).Id,
            Note = model.Note
        });
        return Result.Ok();
    }

    public IList<OrderStatusOption> GetStatuses() =>
        [.. EnumHelper.ToDictionary(typeof(OrderStatus)).Select(x => new OrderStatusOption(Convert.ToInt32(x.Key), x.Value))];

    public async Task<IList<OrderHistoryItem>> GetHistory(long orderId) =>
        await _orderHistoryRepository.Query()
            .Where(x => x.OrderId == orderId)
            .Select(x => new OrderHistoryItem(x.OldStatus.ToString(), x.NewStatus.ToString(), x.CreatedById, x.CreatedBy.FullName, x.Note, x.CreatedOn))
            .ToListAsync();

    public async Task<byte[]> ExportOrders(SmartTableParam param)
    {
        var query = ApplyFilter(await VisibleOrders(), param.ReadFilter<OrderGridFilter>());
        var orders = await query
            .Select(x => new OrderExportVm
            {
                Id = x.Id,
                OrderStatus = (int)x.OrderStatus,
                IsMasterOrder = x.IsMasterOrder,
                DiscountAmount = x.DiscountAmount,
                CreatedOn = x.CreatedOn,
                OrderStatusString = x.OrderStatus.GetDisplayName(),
                PaymentFeeAmount = x.PaymentFeeAmount,
                OrderTotal = x.OrderTotal,
                Subtotal = x.SubTotal,
                SubtotalWithDiscount = x.SubTotalWithDiscount,
                PaymentMethod = x.PaymentMethod,
                ShippingAmount = x.ShippingFeeAmount,
                ShippingMethod = x.ShippingMethod,
                TaxAmount = x.TaxAmount,
                CustomerId = x.CustomerId,
                CustomerName = x.Customer.FullName,
                CustomerEmail = x.Customer.Email,
                LatestUpdatedOn = x.LatestUpdatedOn,
                Coupon = x.CouponCode,
                Items = x.OrderItems.Count(),
                BillingAddressId = x.BillingAddressId,
                BillingAddressAddressLine1 = x.BillingAddress.AddressLine1,
                BillingAddressAddressLine2 = x.BillingAddress.AddressLine2,
                BillingAddressContactName = x.BillingAddress.ContactName,
                BillingAddressCountryName = x.BillingAddress.Country.Name,
                BillingAddressDistrictName = x.BillingAddress.District.Name,
                BillingAddressZipCode = x.BillingAddress.ZipCode,
                BillingAddressPhone = x.BillingAddress.Phone,
                BillingAddressStateOrProvinceName = x.BillingAddress.StateOrProvince.Name,
                ShippingAddressAddressLine1 = x.ShippingAddress.AddressLine1,
                ShippingAddressAddressLine2 = x.ShippingAddress.AddressLine2,
                ShippingAddressId = x.ShippingAddressId,
                ShippingAddressContactName = x.ShippingAddress.ContactName,
                ShippingAddressCountryName = x.ShippingAddress.Country.Name,
                ShippingAddressDistrictName = x.ShippingAddress.District.Name,
                ShippingAddressPhone = x.ShippingAddress.Phone,
                ShippingAddressStateOrProvinceName = x.ShippingAddress.StateOrProvince.Name,
                ShippingAddressZipCode = x.ShippingAddress.ZipCode
            })
            .ToListAsync();

        foreach (var order in orders)
        {
            order.SubtotalString = _currencyService.FormatCurrency(order.Subtotal);
            order.DiscountAmountString = _currencyService.FormatCurrency(order.DiscountAmount);
            order.SubtotalWithDiscountString = _currencyService.FormatCurrency(order.SubtotalWithDiscount);
            order.TaxAmountString = _currencyService.FormatCurrency(order.TaxAmount);
            order.ShippingAmountString = _currencyService.FormatCurrency(order.ShippingAmount);
            order.PaymentFeeAmountString = _currencyService.FormatCurrency(order.PaymentFeeAmount);
            order.OrderTotalString = _currencyService.FormatCurrency(order.OrderTotal);
        }

        return ToCsv(CsvConverter.ExportCsv(orders));
    }

    public async Task<byte[]> ExportOrderLines(SmartTableParam param)
    {
        var query = _orderItemRepository.Query();
        var orderIds = ApplyFilter(_orderRepository.Query(), param.ReadFilter<OrderGridFilter>()).Select(o => o.Id);
        query = query.Where(x => orderIds.Contains(x.Order.Id));

        var orderItems = await query
            .Select(x => new OrderLineExportVm()
            {
                Id = x.Id,
                OrderStatus = (int)x.Order.OrderStatus,
                IsMasterOrder = x.Order.IsMasterOrder,
                DiscountAmount = x.Order.DiscountAmount,
                CreatedOn = x.Order.CreatedOn,
                OrderStatusString = x.Order.OrderStatus.ToString(),
                PaymentFeeAmount = x.Order.PaymentFeeAmount,
                OrderTotal = x.Order.OrderTotal,
                Subtotal = x.Order.SubTotal,
                SubtotalWithDiscount = x.Order.SubTotalWithDiscount,
                PaymentMethod = x.Order.PaymentMethod,
                ShippingAmount = x.Order.ShippingFeeAmount,
                ShippingMethod = x.Order.ShippingMethod,
                TaxAmount = x.Order.TaxAmount,
                CustomerId = x.Order.CustomerId,
                CustomerName = x.Order.Customer.FullName,
                CustomerEmail = x.Order.Customer.Email,
                LatestUpdatedOn = x.Order.LatestUpdatedOn,
                Coupon = x.Order.CouponCode,
                Items = x.Order.OrderItems.Count(),
                BillingAddressId = x.Order.BillingAddressId,
                BillingAddressAddressLine1 = x.Order.BillingAddress.AddressLine1,
                BillingAddressAddressLine2 = x.Order.BillingAddress.AddressLine2,
                BillingAddressContactName = x.Order.BillingAddress.ContactName,
                BillingAddressCountryName = x.Order.BillingAddress.Country.Name,
                BillingAddressDistrictName = x.Order.BillingAddress.District.Name,
                BillingAddressZipCode = x.Order.BillingAddress.ZipCode,
                BillingAddressPhone = x.Order.BillingAddress.Phone,
                BillingAddressStateOrProvinceName = x.Order.BillingAddress.StateOrProvince.Name,
                ShippingAddressAddressLine1 = x.Order.ShippingAddress.AddressLine1,
                ShippingAddressAddressLine2 = x.Order.ShippingAddress.AddressLine2,
                ShippingAddressId = x.Order.ShippingAddressId,
                ShippingAddressContactName = x.Order.ShippingAddress.ContactName,
                ShippingAddressCountryName = x.Order.ShippingAddress.Country.Name,
                ShippingAddressDistrictName = x.Order.ShippingAddress.District.Name,
                ShippingAddressPhone = x.Order.ShippingAddress.Phone,
                ShippingAddressStateOrProvinceName = x.Order.ShippingAddress.StateOrProvince.Name,
                ShippingAddressZipCode = x.Order.ShippingAddress.ZipCode,
                OrderLineDiscountAmount = x.DiscountAmount,
                OrderLineQuantity = x.Quantity,
                OrderLineTaxAmount = x.TaxAmount,
                OrderLineTaxPercent = x.TaxPercent,
                OrderLineId = x.Id,
                ProductId = x.ProductId,
                ProductName = x.Product.Name,
                ProductPrice = x.ProductPrice
            })
            .ToListAsync();

        foreach (var item in orderItems)
        {
            item.SubtotalString = _currencyService.FormatCurrency(item.Subtotal);
            item.DiscountAmountString = _currencyService.FormatCurrency(item.DiscountAmount);
            item.SubtotalWithDiscountString = _currencyService.FormatCurrency(item.SubtotalWithDiscount);
            item.TaxAmountString = _currencyService.FormatCurrency(item.TaxAmount);
            item.ShippingAmountString = _currencyService.FormatCurrency(item.ShippingAmount);
            item.PaymentFeeAmountString = _currencyService.FormatCurrency(item.PaymentFeeAmount);
            item.OrderTotalString = _currencyService.FormatCurrency(item.OrderTotal);
            item.OrderLineTaxAmountString = _currencyService.FormatCurrency(item.OrderLineTaxAmount);
            item.OrderLineProductPriceString = _currencyService.FormatCurrency(item.ProductPrice);
            item.OrderLineDiscountAmountString = _currencyService.FormatCurrency(item.OrderLineDiscountAmount);
            item.OrderLineTotalString = _currencyService.FormatCurrency(item.OrderLineTotal);
            item.OrderLineRowTotalString = _currencyService.FormatCurrency(item.OrderLineRowTotal);
        }

        return ToCsv(CsvConverter.ExportCsv(orderItems));
    }

    public async Task<Result<byte[]>> RenderInvoice(long id, CancellationToken cancellationToken)
    {
        var order = await _orderRepository.Query()
            .Include(x => x.ShippingAddress).ThenInclude(x => x.District)
            .Include(x => x.ShippingAddress).ThenInclude(x => x.StateOrProvince)
            .Include(x => x.ShippingAddress).ThenInclude(x => x.Country)
            .Include(x => x.OrderItems).ThenInclude(x => x.Product)
            .Include(x => x.OrderItems).ThenInclude(x => x.Product).ThenInclude(x => x.OptionCombinations).ThenInclude(x => x.Option)
            .Include(x => x.Customer)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        var access = await CheckAccess(order);
        if (!access.Success)
        {
            return Result.Fail<byte[]>(access.Error);
        }

        // The affiliate commission is shown to staff who may see affiliates.
        var commission = await _backOffice.Can(Permissions.AffiliatesView)
            ? await _commissionRepository.Query().Where(x => x.OrderId == order.Id).Select(x => new { x.Amount, x.Status }).FirstOrDefaultAsync()
            : null;
        var model = new OrderDetailVm(_currencyService)
        {
            Id = order.Id,
            AffiliateCommissionAmount = commission?.Amount,
            AffiliateCommissionStatus = commission == null ? null : (int)commission.Status,
            CreatedOn = order.CreatedOn,
            OrderStatus = (int)order.OrderStatus,
            OrderStatusString = order.OrderStatus.ToString(),
            CustomerId = order.CustomerId,
            CustomerName = order.Customer.FullName,
            CustomerEmail = order.Customer.Email,
            ShippingMethod = order.ShippingMethod,
            PaymentMethod = order.PaymentMethod,
            PaymentFeeAmount = order.PaymentFeeAmount,
            Subtotal = order.SubTotal,
            DiscountAmount = order.DiscountAmount,
            SubTotalWithDiscount = order.SubTotalWithDiscount,
            TaxAmount = order.TaxAmount,
            ShippingAmount = order.ShippingFeeAmount,
            OrderTotal = order.OrderTotal,
            ShippingAddress = new ShippingAddressVm
            {
                AddressLine1 = order.ShippingAddress.AddressLine1,
                CityName = order.ShippingAddress.City,
                ZipCode = order.ShippingAddress.ZipCode,
                ContactName = order.ShippingAddress.ContactName,
                DistrictName = order.ShippingAddress.District?.Name,
                StateOrProvinceName = order.ShippingAddress.StateOrProvince.Name,
                Phone = order.ShippingAddress.Phone
            },
            OrderItems = [.. order.OrderItems.Select(x => new OrderItemVm(_currencyService)
            {
                Id = x.Id,
                ProductId = x.Product.Id,
                ProductName = x.Product.Name,
                ProductPrice = x.ProductPrice,
                Quantity = x.Quantity,
                DiscountAmount = x.DiscountAmount,
                TaxAmount = x.TaxAmount,
                TaxPercent = x.TaxPercent,
                VariationOptions = OrderItemVm.GetVariationOption(x.Product)
            })]
        };

        var html = await _templateRenderer.RenderAsync<InvoicePdf>(new Dictionary<string, object> { [nameof(InvoicePdf.Model)] = model });
        return Result.Ok(await _pdfConverter.ConvertAsync(html, cancellationToken));
    }

    private Task<IQueryable<Order>> VisibleOrders() => Task.FromResult(_orderRepository.Query());

    public async Task<Result<OrderStockInfo>> GetStock(long id)
    {
        var order = await _orderRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        var access = await CheckAccess(order);
        return access.Success ? Result.Ok(await _orderStock.GetOrderStock(id)) : Result.Fail<OrderStockInfo>(access.Error);
    }

    private static Task<Result> CheckAccess(Order order) =>
        Task.FromResult(order == null ? Result.Fail(ResultErrors.NotFound) : Result.Ok());

    private static IQueryable<Order> ApplyFilter(IQueryable<Order> query, OrderGridFilter filter)
    {
        if (filter.Id.HasValue)
        {
            query = query.Where(x => x.Id == filter.Id.Value);
        }

        if (filter.Status.HasValue)
        {
            var status = (OrderStatus)filter.Status.Value;
            query = query.Where(x => x.OrderStatus == status);
        }

        if (filter.Statuses.Count > 0)
        {
            var statuses = filter.Statuses.Select(x => (OrderStatus)x).ToList();
            query = query.Where(x => statuses.Contains(x.OrderStatus));
        }

        if (!string.IsNullOrWhiteSpace(filter.CustomerName))
        {
            query = query.WhereContainsText(x => x.Customer.FullName, filter.CustomerName);
        }

        if (filter.PaymentMethods.Count > 0)
        {
            query = query.Where(x => filter.PaymentMethods.Contains(x.PaymentMethod));
        }

        var channels = filter.Channels
            .Select(x => x?.Trim().ToLowerInvariant() switch { "pos" => SalesChannel.Pos, "online" => (SalesChannel?)SalesChannel.Online, _ => null })
            .Where(x => x.HasValue)
            .Select(x => x.Value)
            .Distinct()
            .ToList();
        if (channels.Count > 0)
        {
            query = query.Where(x => channels.Contains(x.SalesChannel));
        }

        query = query.WhereInDateRange(x => x.CreatedOn, filter.Created);
        query = query.WhereInNumberRange(x => x.OrderTotal, filter.Total);
        return query;
    }

    private static ShippingAddressVm ToAddressVm(OrderAddress address) => address == null ? null : new ShippingAddressVm
    {
        ContactName = address.ContactName,
        Phone = address.Phone,
        // ShippingAddressVm.AddressLine2 is computed (district, city…): the street's second line joins the first.
        AddressLine1 = string.Join(", ", new[] { address.AddressLine1, address.AddressLine2 }.Where(x => !string.IsNullOrWhiteSpace(x))),
        CityName = address.City,
        ZipCode = address.ZipCode,
        DistrictName = address.District?.Name,
        StateOrProvinceName = address.StateOrProvince?.Name,
        CountryName = address.Country?.Name
    };

    /// <summary>MS Excel needs the BOM to display UTF-8 correctly.</summary>
    private static byte[] ToCsv(string csv) => [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(csv)];
}
