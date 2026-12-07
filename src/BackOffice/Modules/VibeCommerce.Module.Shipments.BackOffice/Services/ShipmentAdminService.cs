using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Payments.Models;
using VibeCommerce.Module.Shipments.BackOffice.ViewModels;
using VibeCommerce.Module.Shipments.Models;
using VibeCommerce.Module.Shipments.Services;

namespace VibeCommerce.Module.Shipments.BackOffice.Services;

/// <summary>Shipments of the back office (created by hand or booked with a carrier); vendors only see and create their own.</summary>
public interface IShipmentAdminService
{
    /// <summary>The "create shipment" dialog: what is left to ship from a warehouse, parcel estimate, cash to collect, carriers.</summary>
    Task<Result<ShipmentDraft>> GetItemsToShip(long orderId, long warehouseId);

    Task<Result<IList<ShipmentListItem>>> GetByOrder(long orderId);

    Task<SmartTableResult<ShipmentListItem>> GetGrid(SmartTableParam param);

    Task<Result<ShipmentDetail>> Get(long id);

    /// <summary>Fees and services of every available carrier for the parcel.</summary>
    Task<Result<IList<CarrierQuotes>>> Quote(ShipmentForm model);

    /// <summary>Creates the shipment (lines with a quantity to ship), booking it with the carrier first; returns its id.</summary>
    Task<Result<long>> Create(ShipmentForm model);

    Task<Result> Sync(long id);

    Task<Result> Cancel(long id, string reason);

    Task<Result> SetStatus(long id, ManualShipmentUpdate update);

    /// <summary>Pins (or clears) the drop-off point on the map; also takes the warehouse pin when the shipment has none yet.</summary>
    Task<Result> SetDestination(long id, ShipmentPointForm point);

    Task<Result<string>> GetLabelUrl(long id);

    Task<IList<CarrierOption>> GetCarriers();

    /// <summary>Hands a manual shipment still on its way to one of the store's shippers (null = nobody); courier name/phone follow.</summary>
    Task<Result> AssignShipper(long id, long? shipperId);

    /// <summary>Records that the cash collected on delivery reached the store (or undoes it).</summary>
    Task<Result> SetCodReceived(long id, bool received);
}

public class ShipmentAdminService(
    IRepository<Shipment> shipmentRepository,
    IShipmentService shipmentService,
    IRepository<Order> orderRepository,
    IRepository<OrderItem> orderItemRepository,
    IRepository<Payment> paymentRepository,
    IRepository<User> userRepository,
    IShippingCarrierRegistry carriers,
    IShipmentTrackingService tracking,
    IShipmentQueryService queries,
    IShipmentAddressService addresses,
    IParcelEstimator parcels,
    IGeocoder geocoder,
    IBackOfficeContext backOffice,
    ILogger<ShipmentAdminService> logger) : IShipmentAdminService
{
    private const string CashOnDelivery = "CashOnDelivery";

    private readonly IRepository<Shipment> _shipmentRepository = shipmentRepository;
    private readonly IShipmentService _shipmentService = shipmentService;
    private readonly IRepository<Order> _orderRepository = orderRepository;
    private readonly IRepository<OrderItem> _orderItemRepository = orderItemRepository;
    private readonly IRepository<Payment> _paymentRepository = paymentRepository;
    private readonly IRepository<User> _userRepository = userRepository;
    private readonly IShippingCarrierRegistry _carriers = carriers;
    private readonly IShipmentTrackingService _tracking = tracking;
    private readonly IShipmentQueryService _queries = queries;
    private readonly IShipmentAddressService _addresses = addresses;
    private readonly IParcelEstimator _parcels = parcels;
    private readonly IGeocoder _geocoder = geocoder;
    private readonly IBackOfficeContext _backOffice = backOffice;
    private readonly ILogger<ShipmentAdminService> _logger = logger;

    public async Task<Result<ShipmentDraft>> GetItemsToShip(long orderId, long warehouseId)
    {
        var order = await _orderRepository.Query().FirstOrDefaultAsync(x => x.Id == orderId);
        var access = CheckOrder(order);
        if (!access.Success)
        {
            return Result.Fail<ShipmentDraft>(access.Error);
        }

        var items = await _shipmentService.GetItemToShip(orderId, warehouseId);
        foreach (var item in items)
        {
            item.QuantityToShip = Math.Max(0, Math.Min(item.OrderedQuantity - item.ShippedQuantity, item.AvailableQuantity));
        }

        var parcel = await _parcels.Estimate(items.Where(x => x.QuantityToShip > 0).Select(x => (x.ProductId, x.QuantityToShip)));
        var origin = await _addresses.Warehouse(warehouseId);
        var destination = await _addresses.OrderDestination(orderId);

        // Cash on delivery: what the customer still owes, minus what other open shipments already collect.
        var paid = await _paymentRepository.Query()
            .Where(x => x.OrderId == order.Id && x.Status == PaymentStatus.Succeeded)
            .SumAsync(x => (decimal?)x.Amount) ?? 0;
        var codElsewhere = await _shipmentRepository.Query()
            .Where(x => x.OrderId == order.Id && x.Status != ShipmentStatus.Cancelled && x.Status != ShipmentStatus.Returned)
            .SumAsync(x => (decimal?)x.CodAmount) ?? 0;
        var cod = order.PaymentMethod == CashOnDelivery ? Math.Max(0, order.OrderTotal - paid - codElsewhere) : 0;

        return Result.Ok(new ShipmentDraft
        {
            OrderId = orderId,
            WarehouseId = warehouseId,
            Items = items,
            Weight = parcel.Weight,
            Length = parcel.Length,
            Width = parcel.Width,
            Height = parcel.Height,
            CodAmount = cod,
            OriginAddress = origin?.FullAddress,
            OriginLatitude = origin?.Point?.Latitude,
            OriginLongitude = origin?.Point?.Longitude,
            ReceiverName = destination?.Name,
            ReceiverPhone = destination?.Phone,
            DestinationAddress = destination?.FullAddress,
            PaymentMethod = order.PaymentMethod,
            OrderTotal = order.OrderTotal,
            PaidAmount = paid,
            CodOnOtherShipments = codElsewhere,
            Carriers = await GetCarriers()
        });
    }

    public async Task<IList<CarrierOption>> GetCarriers()
    {
        var list = new List<CarrierOption>();
        foreach (var carrier in _carriers.All)
        {
            var f = carrier.Features;
            list.Add(new CarrierOption(carrier.Id, carrier.Name, await carrier.IsAvailable(),
                f.HasFlag(CarrierFeatures.Quote), f.HasFlag(CarrierFeatures.Booking), f.HasFlag(CarrierFeatures.Cancel),
                f.HasFlag(CarrierFeatures.Label), f.HasFlag(CarrierFeatures.LiveLocation), f.HasFlag(CarrierFeatures.NeedsCoordinates)));
        }

        // Manual first, then by name.
        return [.. list.OrderBy(x => x.Id == ShippingCarriers.Manual ? 0 : 1).ThenBy(x => x.Name)];
    }

    public async Task<Result<IList<ShipmentListItem>>> GetByOrder(long orderId)
    {
        var order = await _orderRepository.Query().FirstOrDefaultAsync(x => x.Id == orderId);
        var access = CheckOrder(order);
        if (!access.Success)
        {
            return Result.Fail<IList<ShipmentListItem>>(access.Error);
        }

        IList<ShipmentListItem> shipments = await _shipmentRepository.Query()
            .Where(x => x.OrderId == orderId)
            .OrderBy(x => x.Id)
            .Select(ListItem)
            .ToListAsync();
        return Result.Ok(shipments);
    }

    private static readonly System.Linq.Expressions.Expression<Func<Shipment, ShipmentListItem>> ListItem = x =>
        new ShipmentListItem(x.Id, x.TrackingNumber, x.OrderId, x.Warehouse.Name, x.CreatedOn, x.CarrierId, x.ServiceName, x.Status,
            x.CarrierStatus, x.StatusReason, x.ShippingCost, x.CodAmount, x.Order.ShippingAddress.ContactName, x.DeliveredOn, x.LastSyncError,
            x.ShipperId, x.Shipper.FullName, x.CodTransferredOn);

    public async Task<SmartTableResult<ShipmentListItem>> GetGrid(SmartTableParam param)
    {
        var query = _shipmentRepository.Query();
        var search = param.ReadFilter<ShipmentGridSearch>();
        if (!string.IsNullOrWhiteSpace(search.TrackingNumber))
        {
            query = query.WhereContainsText(x => x.TrackingNumber, search.TrackingNumber);
        }

        if (search.OrderId is { } orderId)
        {
            query = query.Where(x => x.OrderId == orderId);
        }

        if (search.Status is { Count: > 0 } statuses)
        {
            query = query.Where(x => statuses.Contains(x.Status));
        }

        if (search.Carrier is { Count: > 0 } carrierIds)
        {
            query = query.Where(x => carrierIds.Contains(x.CarrierId));
        }

        if (search.CreatedOn?.Before is { } before)
        {
            query = query.Where(x => x.CreatedOn <= before);
        }

        if (search.CreatedOn?.After is { } after)
        {
            query = query.Where(x => x.CreatedOn >= after);
        }

        if (search.Shipper is { Count: > 0 } shipperIds)
        {
            query = query.Where(x => x.ShipperId != null && shipperIds.Contains(x.ShipperId.Value));
        }

        if (search.Cod?.Contains("held") == true)
        {
            query = query.Where(x => x.Status == ShipmentStatus.Delivered && x.CodAmount > 0 && x.CodTransferredOn == null);
        }

        query = query.WhereInDateRange(x => x.CreatedOn, search.Created);
        return query.ToSmartTableResult(param, ListItem);
    }

    public async Task<Result<ShipmentDetail>> Get(long id)
    {
        var shipment = await _shipmentRepository.Query()
            .Where(x => x.Id == id)
            .Select(x => new ShipmentDetail
            {
                Id = x.Id,
                OrderId = x.OrderId,
                VendorId = x.VendorId,
                WarehouseName = x.Warehouse.Name,
                TrackingNumber = x.TrackingNumber,
                CreatedOn = x.CreatedOn,
                CarrierId = x.CarrierId,
                ShippingCost = x.ShippingCost,
                CodAmount = x.CodAmount,
                CodTransferredOn = x.CodTransferredOn,
                Weight = x.Weight,
                Length = x.Length,
                Width = x.Width,
                Height = x.Height,
                Note = x.Note,
                LastSyncedOn = x.LastSyncedOn,
                LastSyncError = x.LastSyncError,
                RestockedOn = x.RestockedOn,
                ShipperId = x.ShipperId,
                ShipperName = x.Shipper.FullName,
                ShipperPhone = x.Shipper.PhoneNumber,
                ShippingAddress = new ShipmentAddress
                {
                    AddressLine1 = x.Order.ShippingAddress.AddressLine1,
                    AddressLine2 = x.Order.ShippingAddress.AddressLine2,
                    ContactName = x.Order.ShippingAddress.ContactName,
                    DistrictName = x.Order.ShippingAddress.District.Name,
                    StateOrProvinceName = x.Order.ShippingAddress.StateOrProvince.Name,
                    Phone = x.Order.ShippingAddress.Phone
                },
                Items = x.Items.Select(i => new ShipmentDetailItem
                {
                    Id = i.Id,
                    ProductId = i.Product.Id,
                    ProductName = i.Product.Name,
                    ProductSku = i.Product.Sku,
                    Quantity = i.Quantity
                }).ToList()
            })
            .FirstOrDefaultAsync();

        if (shipment == null)
        {
            return Result.Fail<ShipmentDetail>(ResultErrors.NotFound);
        }

        shipment.Tracking = await _queries.GetTracking(id);
        shipment.Carrier = (await GetCarriers()).FirstOrDefault(x => string.Equals(x.Id, shipment.CarrierId, StringComparison.OrdinalIgnoreCase));
        var status = (ShipmentStatus)shipment.Tracking.Status;
        var open = !ShipmentStatuses.IsFinal(status) || status == ShipmentStatus.Problem;
        var booked = shipment.Carrier is { CanBook: true } && !string.IsNullOrWhiteSpace(shipment.TrackingNumber);
        shipment.CanCancel = open && (!booked || shipment.Carrier.CanCancel);
        shipment.CanSetStatus = shipment.CarrierId == ShippingCarriers.Manual;
        shipment.CanAssignShipper = shipment.CanSetStatus && !ShipmentStatuses.IsFinal(status);
        return Result.Ok(shipment);
    }

    public async Task<Result<IList<CarrierQuotes>>> Quote(ShipmentForm model)
    {
        var prepared = await Prepare(model);
        if (!prepared.Success)
        {
            return Result.Fail<IList<CarrierQuotes>>(prepared.Error);
        }

        var result = new List<CarrierQuotes>();
        foreach (var carrier in _carriers.All.Where(x => x.Features.HasFlag(CarrierFeatures.Quote)))
        {
            if (!string.IsNullOrWhiteSpace(model.CarrierId) && model.CarrierId != ShippingCarriers.Manual
                && !string.Equals(carrier.Id, model.CarrierId, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!await carrier.IsAvailable())
            {
                continue;
            }

            var request = prepared.Value;
            var located = await LocatePoints(carrier, request, forMap: false);
            Result<IList<CarrierQuote>> quoted;
            if (!located.Success)
            {
                quoted = Result.Fail<IList<CarrierQuote>>(located.Error);
            }
            else
            {
                try
                {
                    quoted = await carrier.Quote(request);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Quote of {Carrier} failed", carrier.Id);
                    quoted = Result.Fail<IList<CarrierQuote>>("Không lấy được giá, vui lòng thử lại.");
                }
            }

            result.Add(new CarrierQuotes(carrier.Id, carrier.Name, quoted.Success ? quoted.Value : [], quoted.Success ? null : quoted.Error));
        }

        return Result.Ok<IList<CarrierQuotes>>(result);
    }

    public async Task<Result<long>> Create(ShipmentForm model)
    {
        var carrierId = string.IsNullOrWhiteSpace(model.CarrierId) ? ShippingCarriers.Manual : model.CarrierId.Trim();
        var carrier = _carriers.Find(carrierId);
        if (carrier == null)
        {
            return Result.Fail<long>("Đơn vị vận chuyển không hợp lệ.");
        }

        var manual = !carrier.Features.HasFlag(CarrierFeatures.Booking);
        if (!manual && !await carrier.IsAvailable())
        {
            return Result.Fail<long>($"{carrier.Name} chưa được bật hoặc chưa cấu hình (Cài đặt > Vận chuyển).");
        }

        if (manual && !string.IsNullOrWhiteSpace(model.TrackingUrl) && !ShipmentTrackingService.IsHttpUrl(model.TrackingUrl))
        {
            return Result.Fail<long>("Link theo dõi phải là địa chỉ http(s) đầy đủ.");
        }

        if (model.ShippingCost is < 0)
        {
            return Result.Fail<long>("Phí vận chuyển không được âm.");
        }

        User shipper = null;
        if (model.ShipperId is { } shipperId)
        {
            if (!manual)
            {
                return Result.Fail<long>("Chỉ giao cho người giao hàng của cửa hàng khi tự giao (không qua đơn vị vận chuyển).");
            }

            shipper = await FindShipper(shipperId);
            if (shipper == null)
            {
                return Result.Fail<long>(ShipperNotFound);
            }
        }

        var prepared = await Prepare(model);
        if (!prepared.Success)
        {
            return Result.Fail<long>(prepared.Error);
        }

        var request = prepared.Value;
        var currentUser = await _backOffice.GetUser();
        var now = DateTimeOffset.UtcNow;
        var shipment = new Shipment
        {
            OrderId = model.OrderId,
            WarehouseId = model.WarehouseId,
            CreatedById = currentUser.Id,
            CreatedOn = now,
            LatestUpdatedOn = now,
            // A vendor's sub-order ships for that vendor (its portal lists the shipment).
            VendorId = await _orderRepository.Query().Where(x => x.Id == model.OrderId).Select(x => x.VendorId).FirstOrDefaultAsync(),
            CarrierId = carrier.Id,
            Weight = request.Parcel.Weight,
            Length = request.Parcel.Length,
            Width = request.Parcel.Width,
            Height = request.Parcel.Height,
            CodAmount = request.CodAmount,
            Note = Clean(model.Note, 2000),
            OriginLatitude = request.From.Point?.Latitude,
            OriginLongitude = request.From.Point?.Longitude,
        };

        // Every shipment gets its points on the map when the address can be found (required only for carriers working from coordinates).
        var located = await LocatePoints(carrier, request, forMap: true);
        if (!located.Success)
        {
            return Result.Fail<long>(located.Error);
        }

        shipment.DestinationLatitude = request.To.Point?.Latitude;
        shipment.DestinationLongitude = request.To.Point?.Longitude;

        if (manual)
        {
            shipment.TrackingNumber = Clean(model.TrackingNumber, 450);
            shipment.TrackingUrl = Clean(model.TrackingUrl, 2048);
            shipment.ServiceName = Clean(model.ServiceName, 450);
            shipment.ShippingCost = model.ShippingCost;
            shipment.CourierName = Clean(model.CourierName, 450) ?? shipper?.FullName;
            shipment.CourierPhone = Clean(model.CourierPhone, 64) ?? shipper?.PhoneNumber;
            shipment.ShipperId = shipper?.Id;
        }
        else
        {
            var booked = await carrier.Book(request);
            if (!booked.Success)
            {
                return Result.Fail<long>(booked.Error);
            }

            var booking = booked.Value;
            shipment.TrackingNumber = booking.TrackingNumber;
            shipment.ServiceName = booking.ServiceName;
            shipment.ShippingCost = booking.Fee;
            shipment.ExpectedDeliveryOn = booking.ExpectedDeliveryOn;
            shipment.TrackingUrl = booking.TrackingUrl;
            shipment.CarrierStatus = booking.CarrierStatus;
            shipment.Status = booking.Status;
        }

        foreach (var item in model.Items.Where(x => x.QuantityToShip > 0))
        {
            shipment.Items.Add(new ShipmentItem
            {
                Shipment = shipment,
                Quantity = item.QuantityToShip,
                ProductId = item.ProductId,
                OrderItemId = item.OrderItemId
            });
        }

        var created = await _shipmentService.CreateShipment(shipment);
        if (!created.Success)
        {
            if (!manual)
            {
                // The parcel is booked but the goods could not leave the warehouse: call the courier off.
                var undone = await carrier.Cancel(shipment, "Shop huỷ: không xuất được hàng khỏi kho");
                if (!undone.Success)
                {
                    _logger.LogWarning("Booking {TrackingNumber} at {Carrier} could not be cancelled: {Error}", shipment.TrackingNumber, carrier.Id, undone.Error);
                    return Result.Fail<long>($"{created.Error} Lưu ý: đơn {shipment.TrackingNumber} đã đặt với {carrier.Name} nhưng chưa huỷ được ({undone.Error}), hãy huỷ trên trang của {carrier.Name}.");
                }
            }

            return Result.Fail<long>(created.Error);
        }

        await _tracking.OnShipmentCreated(shipment.Id, currentUser.Id);
        return Result.Ok(shipment.Id);
    }

    public async Task<Result> Sync(long id)
    {
        var access = await CheckShipment(id);
        return access.Success ? await _tracking.Sync(id) : access;
    }

    public async Task<Result> Cancel(long id, string reason)
    {
        var access = await CheckShipment(id);
        if (!access.Success)
        {
            return access;
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return Result.Fail("Nhập lý do huỷ vận đơn.");
        }

        var user = await _backOffice.GetUser();
        return await _tracking.Cancel(id, Clean(reason, 500), user.Id);
    }

    public async Task<Result> SetStatus(long id, ManualShipmentUpdate update)
    {
        var access = await CheckShipment(id);
        if (!access.Success)
        {
            return access;
        }

        var user = await _backOffice.GetUser();
        return await _tracking.SetManualStatus(id, update, user.Id);
    }

    public async Task<Result> SetDestination(long id, ShipmentPointForm point)
    {
        var access = await CheckShipment(id);
        if (!access.Success)
        {
            return access;
        }

        var latitude = point?.Latitude;
        var longitude = point?.Longitude;
        if ((latitude == null) != (longitude == null) || (latitude is { } lat && longitude is { } lng && !GeoPoint.IsValid(lat, lng)))
        {
            return Result.Fail("Điểm giao trên bản đồ không hợp lệ.");
        }

        var shipment = await _shipmentRepository.Query().FirstAsync(x => x.Id == id);
        shipment.DestinationLatitude = latitude;
        shipment.DestinationLongitude = longitude;
        if (shipment.OriginLatitude == null && (await _addresses.Warehouse(shipment.WarehouseId))?.Point is { } origin)
        {
            shipment.OriginLatitude = origin.Latitude;
            shipment.OriginLongitude = origin.Longitude;
        }

        shipment.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _shipmentRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public const string ShipperNotFound = "Người giao hàng không tồn tại hoặc đang bị khoá.";

    public async Task<Result> AssignShipper(long id, long? shipperId)
    {
        var shipment = await _shipmentRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (shipment == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (shipment.CarrierId != ShippingCarriers.Manual)
        {
            return Result.Fail("Vận đơn của đơn vị vận chuyển không giao cho người giao hàng của cửa hàng.");
        }

        if (ShipmentStatuses.IsFinal(shipment.Status))
        {
            return Result.Fail("Vận đơn đã kết thúc, không đổi người giao hàng được.");
        }

        if (shipment.ShipperId == shipperId)
        {
            return Result.Ok();
        }

        User shipper = null;
        if (shipperId is { } newId)
        {
            shipper = await FindShipper(newId);
            if (shipper == null)
            {
                return Result.Fail(ShipperNotFound);
            }
        }

        var user = await _backOffice.GetUser();
        shipment.ShipperId = shipper?.Id;
        shipment.CourierName = shipper?.FullName;
        shipment.CourierPhone = shipper?.PhoneNumber;
        shipment.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _shipmentRepository.SaveChangesAsync();
        await _tracking.Apply(id, new CarrierUpdate
        {
            Status = shipment.Status,
            Description = shipper == null ? "Bỏ phân công người giao hàng" : $"Giao cho người giao hàng {shipper.FullName}"
        }, ShipmentEventSource.Staff, user.Id);
        return Result.Ok();
    }

    public async Task<Result> SetCodReceived(long id, bool received)
    {
        var shipment = await _shipmentRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (shipment == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (shipment.CodAmount <= 0)
        {
            return Result.Fail("Vận đơn không thu hộ (COD).");
        }

        if (received && shipment.Status != ShipmentStatus.Delivered)
        {
            return Result.Fail("Chỉ ghi nhận tiền thu hộ khi đơn đã giao thành công.");
        }

        shipment.CodTransferredOn = received ? shipment.CodTransferredOn ?? DateTimeOffset.UtcNow : null;
        shipment.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _shipmentRepository.SaveChangesAsync();
        return Result.Ok();
    }

    private Task<User> FindShipper(long id) =>
        _userRepository.Query().FirstOrDefaultAsync(x => x.Id == id && x.AccountType == AccountType.Shipper && x.IsActive && !x.IsDeleted);

    public async Task<Result<string>> GetLabelUrl(long id)
    {
        var access = await CheckShipment(id);
        if (!access.Success)
        {
            return Result.Fail<string>(access.Error);
        }

        var shipment = await _shipmentRepository.Query().FirstAsync(x => x.Id == id);
        var carrier = _carriers.Find(shipment.CarrierId);
        if (carrier == null || !carrier.Features.HasFlag(CarrierFeatures.Label) || string.IsNullOrWhiteSpace(shipment.TrackingNumber))
        {
            return Result.Fail<string>("Vận đơn này không có nhãn in từ đơn vị vận chuyển.");
        }

        return await carrier.GetLabelUrl(shipment);
    }

    /// <summary>Checks the order and the lines, and builds the carrier request (sender, receiver, parcel, items, cash to collect).</summary>
    private async Task<Result<CarrierRequest>> Prepare(ShipmentForm model)
    {
        var order = await _orderRepository.Query().FirstOrDefaultAsync(x => x.Id == model.OrderId);
        var access = CheckOrder(order);
        if (!access.Success)
        {
            return Result.Fail<CarrierRequest>(access.Error);
        }

        if (model.Items.Any(x => x.QuantityToShip < 0))
        {
            return Result.Fail<CarrierRequest>("Số lượng giao không hợp lệ.");
        }

        var lines = model.Items.Where(x => x.QuantityToShip > 0).ToList();
        if (lines.Count == 0)
        {
            return Result.Fail<CarrierRequest>("Chưa có sản phẩm nào để giao.");
        }

        if (model.CodAmount < 0)
        {
            return Result.Fail<CarrierRequest>("Tiền thu hộ không được âm.");
        }

        if (model.Weight is <= 0 || model.Length is <= 0 || model.Width is <= 0 || model.Height is <= 0)
        {
            return Result.Fail<CarrierRequest>("Khối lượng và kích thước gói hàng phải lớn hơn 0.");
        }

        if ((model.DestinationLatitude == null) != (model.DestinationLongitude == null)
            || (model.DestinationLatitude is { } lat && model.DestinationLongitude is { } lng && !GeoPoint.IsValid(lat, lng)))
        {
            return Result.Fail<CarrierRequest>("Điểm giao trên bản đồ không hợp lệ.");
        }

        // Quantities are checked before calling the carrier (the shipment itself checks them again with the stock).
        var left = await _shipmentService.GetShipmentItem(model.OrderId);
        var itemIds = lines.Select(x => x.OrderItemId).ToList();
        var orderItems = await _orderItemRepository.Query()
            .Where(x => x.Order.Id == model.OrderId && itemIds.Contains(x.Id))
            .Select(x => new { x.Id, x.ProductId, x.Product.Name, x.Product.Sku, x.ProductPrice, x.Quantity, x.DiscountAmount, x.Product.Weight })
            .ToDictionaryAsync(x => x.Id);
        var items = new List<CarrierItem>();
        decimal goodsValue = 0;
        foreach (var line in lines)
        {
            if (!orderItems.TryGetValue(line.OrderItemId, out var orderItem))
            {
                return Result.Fail<CarrierRequest>($"Không tìm thấy dòng hàng {line.OrderItemId} trong đơn.");
            }

            var remaining = left.FirstOrDefault(x => x.OrderItemId == line.OrderItemId);
            if (remaining != null && line.QuantityToShip > remaining.OrderedQuantity - remaining.ShippedQuantity)
            {
                return Result.Fail<CarrierRequest>($"Số lượng giao của {orderItem.Name} vượt quá số còn phải giao ({remaining.OrderedQuantity - remaining.ShippedQuantity}).");
            }

            var unitPrice = orderItem.Quantity > 0 ? Math.Max(0, orderItem.ProductPrice - orderItem.DiscountAmount / orderItem.Quantity) : orderItem.ProductPrice;
            goodsValue += unitPrice * line.QuantityToShip;
            items.Add(new CarrierItem
            {
                Name = orderItem.Name,
                Code = orderItem.Sku,
                Quantity = line.QuantityToShip,
                Price = Math.Round(unitPrice, 0),
                Weight = orderItem.Weight
            });
        }

        var estimate = await _parcels.Estimate(lines.Select(x => (orderItems[x.OrderItemId].ProductId, x.QuantityToShip)));
        var from = await _addresses.Warehouse(model.WarehouseId);
        if (from == null)
        {
            return Result.Fail<CarrierRequest>("Không tìm thấy kho xuất hàng.");
        }

        var to = await _addresses.OrderDestination(model.OrderId);
        if (to == null)
        {
            return Result.Fail<CarrierRequest>("Đơn hàng chưa có địa chỉ giao.");
        }

        to.Point = GeoPoint.Of(model.DestinationLatitude, model.DestinationLongitude);
        return Result.Ok(new CarrierRequest
        {
            OrderId = model.OrderId,
            ClientCode = $"{model.OrderId}-{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}",
            From = from,
            To = to,
            Parcel = new CarrierParcel
            {
                Weight = model.Weight ?? estimate.Weight,
                Length = model.Length ?? estimate.Length,
                Width = model.Width ?? estimate.Width,
                Height = model.Height ?? estimate.Height
            },
            Items = items,
            CodAmount = Math.Round(model.CodAmount, 0),
            GoodsValue = Math.Round(goodsValue, 0),
            ServiceCode = string.IsNullOrWhiteSpace(model.ServiceCode) ? null : model.ServiceCode.Trim(),
            Note = Clean(model.Note, 500)
        });
    }

    /// <summary>
    /// The drop-off point is looked up from the address when staff did not pin it: required for carriers working from coordinates,
    /// best effort for the others (only to show the shipment on the map).
    /// </summary>
    /// <param name="forMap">Also look up the point when the carrier does not need it (creating a shipment, not quoting).</param>
    private async Task<Result> LocatePoints(IShippingCarrier carrier, CarrierRequest request, bool forMap)
    {
        var required = carrier.Features.HasFlag(CarrierFeatures.NeedsCoordinates);
        if (request.To.Point != null || !required && !forMap)
        {
            return Result.Ok();
        }

        GeocodeResult found = null;
        try
        {
            // At least the ward: a province centre would look like a real drop-off point (and send a Grab driver there).
            found = await _geocoder.Locate(request.To, allowProvinceOnly: false);
        }
        catch (Exception) when (!required)
        {
            // The map is a convenience here: a geocoder outage must not stop the shipment.
        }

        if (found == null)
        {
            return required ? Result.Fail($"{carrier.Name} cần vị trí điểm giao: không tìm thấy địa chỉ trên bản đồ, hãy ghim điểm giao.") : Result.Ok();
        }

        request.To.Point = new GeoPoint(found.Latitude, found.Longitude);
        return Result.Ok();
    }

    private async Task<Result> CheckShipment(long id)
    {
        return await _shipmentRepository.Query().AnyAsync(x => x.Id == id) ? Result.Ok() : Result.Fail(ResultErrors.NotFound);
    }

    private static Result CheckOrder(Order order) => order == null ? Result.Fail(ResultErrors.NotFound) : Result.Ok();

    private static string Clean(string value, int max)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        value = value.Trim();
        return value.Length > max ? value[..max] : value;
    }
}
