using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Module.Orders.Events;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;
using VibeCommerce.Module.Shipments.Models;

namespace VibeCommerce.Module.Shipments.Services;

/// <summary>What staff set on a manual shipment (null = unchanged).</summary>
public sealed class ManualShipmentUpdate
{
    public ShipmentStatus Status { get; set; }

    public string Note { get; set; }

    public string TrackingNumber { get; set; }

    public string TrackingUrl { get; set; }

    public string ServiceName { get; set; }

    public string CourierName { get; set; }

    public string CourierPhone { get; set; }

    public string CourierVehicle { get; set; }

    public decimal? ShippingCost { get; set; }
}

/// <summary>
/// Keeps shipments in step with their carriers: applies status updates (webhook, sync, staff), records the journey
/// (<see cref="ShipmentEvent"/>) and the driver's positions, puts the units of cancelled / returned shipments back into
/// stock, and moves the order along (shipping when a shipment is created, delivered when every unit is delivered).
/// </summary>
public interface IShipmentTrackingService
{
    /// <summary>Applies what a carrier (or staff) reports.</summary>
    Task<Result> Apply(long shipmentId, CarrierUpdate update, ShipmentEventSource source, long? userId = null);

    /// <summary>Asks the carrier about the shipment now.</summary>
    Task<Result> Sync(long shipmentId);

    /// <summary>Syncs the open shipments that are due (background job); returns how many were asked.</summary>
    Task<int> SyncDue(CancellationToken cancellationToken = default);

    /// <summary>A carrier called its webhook. Unknown parcels are ignored (Ok), a wrong secret is Forbidden.</summary>
    Task<Result> HandleWebhook(string carrierId, CarrierWebhook webhook);

    /// <summary>Cancels the shipment (at the carrier first when it was booked there); its units go back into stock.</summary>
    Task<Result> Cancel(long shipmentId, string reason, long userId);

    /// <summary>Status / courier / link of a manual shipment.</summary>
    Task<Result> SetManualStatus(long shipmentId, ManualShipmentUpdate update, long userId);

    /// <summary>Moves the order to "shipping" after a shipment was created (when the setting is on).</summary>
    Task OnShipmentCreated(long shipmentId, long userId);

    /// <summary>The driver shows on the map while the shipment is in this status (a carrier with live positions, or an assigned shipper).</summary>
    bool IsLive(Shipment shipment);
}

public class ShipmentTrackingService(
    IRepository<Shipment> shipmentRepository,
    IRepository<ShipmentLocation> locationRepository,
    IRepository<Order> orderRepository,
    IRepository<OrderHistory> orderHistoryRepository,
    IShippingCarrierRegistry carriers,
    IOrderStockService orderStock,
    IDomainEventPublisher events,
    IConfiguration configuration,
    ILogger<ShipmentTrackingService> logger) : IShipmentTrackingService
{
    /// <summary>Statuses an order may be moved forward from automatically.</summary>
    private static readonly OrderStatus[] Advanceable =
        [OrderStatus.New, OrderStatus.PendingPayment, OrderStatus.PaymentReceived, OrderStatus.Invoiced, OrderStatus.Shipping, OrderStatus.Shipped];

    private static readonly ShipmentStatus[] LiveStatuses = [ShipmentStatus.Pending, ShipmentStatus.PickingUp, ShipmentStatus.InTransit, ShipmentStatus.OutForDelivery];

    /// <summary>Statuses in which an assigned shipper is on the road (their position is recorded and shown).</summary>
    public static readonly ShipmentStatus[] ShipperMovingStatuses = [ShipmentStatus.PickingUp, ShipmentStatus.InTransit, ShipmentStatus.OutForDelivery];

    private readonly IRepository<Shipment> _shipmentRepository = shipmentRepository;
    private readonly IRepository<ShipmentLocation> _locationRepository = locationRepository;
    private readonly IRepository<Order> _orderRepository = orderRepository;
    private readonly IRepository<OrderHistory> _orderHistoryRepository = orderHistoryRepository;
    private readonly IShippingCarrierRegistry _carriers = carriers;
    private readonly IOrderStockService _orderStock = orderStock;
    private readonly IDomainEventPublisher _events = events;
    private readonly IConfiguration _configuration = configuration;
    private readonly ILogger<ShipmentTrackingService> _logger = logger;

    public bool IsLive(Shipment shipment) =>
        shipment.CarrierId == ShippingCarriers.Manual
            ? shipment.ShipperId != null && ShipperMovingStatuses.Contains(shipment.Status)
            : LiveStatuses.Contains(shipment.Status) && _carriers.Find(shipment.CarrierId) is { } carrier && carrier.Features.HasFlag(CarrierFeatures.LiveLocation);

    public async Task<Result> Apply(long shipmentId, CarrierUpdate update, ShipmentEventSource source, long? userId = null)
    {
        var shipment = await _shipmentRepository.Query().Include(x => x.Events).FirstOrDefaultAsync(x => x.Id == shipmentId);
        if (shipment == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        var now = DateTimeOffset.UtcNow;
        var oldStatus = shipment.Status;
        var point = update.Courier?.Location;

        foreach (var entry in update.History.OrderBy(x => x.OccurredOn))
        {
            AddEvent(shipment, entry.Status, entry.CarrierStatus, entry.OccurredOn, false, entry.Description, entry.Location, null, source, userId);
        }

        if (update.Status is { } status)
        {
            var description = string.Join(": ", new[] { update.Description ?? ShipmentStatuses.Label(status), update.Reason }.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct());
            AddEvent(shipment, status, update.CarrierStatus, update.OccurredOn ?? now, true, description, update.Location, point, source, userId);
        }

        // The latest step decides (webhooks may arrive out of order); a finished shipment stays finished, and a finishing step wins
        // even when another step carries a later time (a carrier's webhook time and its log can disagree by a few minutes).
        var ordered = shipment.Events.OrderBy(x => x.OccurredOn).ThenBy(x => x.CreatedOn).ToList();
        var latest = ordered.LastOrDefault(x => !CanMove(x.Status)) ?? ordered.LastOrDefault();
        if (latest != null && latest.Status != oldStatus && CanMove(oldStatus))
        {
            shipment.Status = latest.Status;
        }

        if (latest != null && shipment.Status == latest.Status && !string.IsNullOrWhiteSpace(latest.CarrierStatus))
        {
            shipment.CarrierStatus = latest.CarrierStatus;
        }

        if (!string.IsNullOrWhiteSpace(update.Reason))
        {
            shipment.StatusReason = Truncate(update.Reason, 1000);
        }
        else if (shipment.Status != oldStatus)
        {
            shipment.StatusReason = null;
        }

        if (!string.IsNullOrWhiteSpace(update.TrackingUrl))
        {
            shipment.TrackingUrl = Truncate(update.TrackingUrl, 2048);
        }

        if (!string.IsNullOrWhiteSpace(update.TrackingNumber) && string.IsNullOrWhiteSpace(shipment.TrackingNumber))
        {
            shipment.TrackingNumber = update.TrackingNumber;
        }

        shipment.ShippingCost = update.Fee is > 0 ? update.Fee : shipment.ShippingCost;
        shipment.CodAmount = update.CodAmount ?? shipment.CodAmount;
        shipment.CodTransferredOn = update.CodTransferredOn ?? shipment.CodTransferredOn;
        shipment.ExpectedDeliveryOn = update.ExpectedDeliveryOn ?? shipment.ExpectedDeliveryOn;
        if (update.Courier is { } courier)
        {
            shipment.CourierName = Value(courier.Name, shipment.CourierName, 450);
            shipment.CourierPhone = Value(courier.Phone, shipment.CourierPhone, 64);
            shipment.CourierVehicle = Value(courier.Vehicle, shipment.CourierVehicle, 450);
            shipment.CourierPhotoUrl = Value(courier.PhotoUrl, shipment.CourierPhotoUrl, 2048);
        }

        if (point is { } at)
        {
            await RecordPosition(shipment, at, now);
        }

        var moved = shipment.Events.Where(x => x.Status is ShipmentStatus.InTransit or ShipmentStatus.OutForDelivery or ShipmentStatus.Delivered)
            .OrderBy(x => x.OccurredOn).FirstOrDefault();
        // History may bring an earlier step later (a webhook first, the carrier's log on the next sync).
        if (moved != null && (shipment.PickedUpOn == null || moved.OccurredOn < shipment.PickedUpOn))
        {
            shipment.PickedUpOn = moved.OccurredOn;
        }
        if (shipment.Status == ShipmentStatus.Delivered)
        {
            shipment.DeliveredOn ??= shipment.Events.Where(x => x.Status == ShipmentStatus.Delivered).Select(x => (DateTimeOffset?)x.OccurredOn).Min() ?? now;
        }

        shipment.LastSyncedOn = now;
        shipment.LastSyncError = null;
        shipment.LatestUpdatedOn = now;

        if (shipment.Status == oldStatus)
        {
            await _shipmentRepository.SaveChangesAsync();
            return Result.Ok();
        }

        var label = ShipmentStatuses.Label(shipment.Status);
        using (var transaction = _shipmentRepository.BeginTransaction())
        {
            await _shipmentRepository.SaveChangesAsync();
            if (!ShipmentStatuses.Counts(shipment.Status) && shipment.RestockedOn == null)
            {
                var restocked = await _orderStock.ReturnShipment(shipment.OrderId, shipment.Id, $"Vận đơn #{shipment.Id} {label.ToLowerInvariant()}", userId);
                if (restocked.Success)
                {
                    shipment.RestockedOn = now;
                    await _shipmentRepository.SaveChangesAsync();
                }
                else
                {
                    _logger.LogWarning("Units of shipment {ShipmentId} not put back into stock: {Error}", shipment.Id, restocked.Error);
                }
            }

            await transaction.CommitAsync();
        }

        await UpdateOrder(shipment, userId ?? shipment.CreatedById, $"Tự động theo vận đơn #{shipment.Id}: {label.ToLowerInvariant()}");
        return Result.Ok();
    }

    public async Task<Result> Sync(long shipmentId)
    {
        var shipment = await _shipmentRepository.Query().FirstOrDefaultAsync(x => x.Id == shipmentId);
        if (shipment == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        var carrier = _carriers.Find(shipment.CarrierId);
        if (carrier == null || !carrier.Features.HasFlag(CarrierFeatures.Booking) || string.IsNullOrWhiteSpace(shipment.TrackingNumber))
        {
            return Result.Ok();
        }

        Result<CarrierUpdate> tracked;
        try
        {
            tracked = await carrier.Track(shipment);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Tracking shipment {ShipmentId} at {Carrier} failed", shipment.Id, carrier.Id);
            tracked = Result.Fail<CarrierUpdate>("Không kết nối được với đơn vị vận chuyển.");
        }

        if (!tracked.Success)
        {
            shipment.LastSyncedOn = DateTimeOffset.UtcNow;
            shipment.LastSyncError = Truncate(tracked.Error, 1000);
            await _shipmentRepository.SaveChangesAsync();
            return Result.Fail(tracked.Error);
        }

        return await Apply(shipment.Id, tracked.Value, ShipmentEventSource.Sync);
    }

    public async Task<int> SyncDue(CancellationToken cancellationToken = default)
    {
        var settings = ShipmentSettings.Read(_configuration);
        var now = DateTimeOffset.UtcNow;
        var open = await _shipmentRepository.Query()
            .Where(x => x.CarrierId != ShippingCarriers.Manual && x.TrackingNumber != null
                && x.Status != ShipmentStatus.Delivered && x.Status != ShipmentStatus.Returned
                && x.Status != ShipmentStatus.Cancelled && x.Status != ShipmentStatus.Problem
                && x.CreatedOn > now.AddDays(-60))
            .OrderBy(x => x.LastSyncedOn)
            .Take(200)
            .ToListAsync(cancellationToken);

        var due = open.Where(x =>
        {
            var every = IsLive(x) ? TimeSpan.FromSeconds(settings.LiveSyncSeconds) : TimeSpan.FromMinutes(settings.SyncMinutes);
            return x.LastSyncedOn == null || now - x.LastSyncedOn >= every;
        }).Take(50).Select(x => x.Id).ToList();

        foreach (var id in due)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = await Sync(id);
            if (!result.Success)
            {
                _logger.LogInformation("Shipment {ShipmentId} not synced: {Error}", id, result.Error);
            }
        }

        return due.Count;
    }

    public async Task<Result> HandleWebhook(string carrierId, CarrierWebhook webhook)
    {
        var carrier = _carriers.Find(carrierId);
        if (carrier == null || !carrier.Features.HasFlag(CarrierFeatures.Webhook))
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        var parsed = await carrier.ParseWebhook(webhook);
        if (!parsed.Success)
        {
            return parsed;
        }

        var update = parsed.Value;
        if (update == null || string.IsNullOrWhiteSpace(update.TrackingNumber))
        {
            return Result.Ok();
        }

        var shipmentId = await _shipmentRepository.Query()
            .Where(x => x.CarrierId == carrier.Id && x.TrackingNumber == update.TrackingNumber)
            .Select(x => (long?)x.Id)
            .FirstOrDefaultAsync();
        if (shipmentId == null)
        {
            _logger.LogInformation("Webhook of {Carrier} for unknown parcel {TrackingNumber} ignored", carrier.Id, update.TrackingNumber);
            return Result.Ok();
        }

        return await Apply(shipmentId.Value, update, ShipmentEventSource.Webhook);
    }

    public async Task<Result> Cancel(long shipmentId, string reason, long userId)
    {
        var shipment = await _shipmentRepository.Query().FirstOrDefaultAsync(x => x.Id == shipmentId);
        if (shipment == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (ShipmentStatuses.IsFinal(shipment.Status) && shipment.Status != ShipmentStatus.Problem)
        {
            return Result.Fail($"Vận đơn đang ở trạng thái \"{ShipmentStatuses.Label(shipment.Status)}\", không huỷ được nữa.");
        }

        reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        var carrier = _carriers.Find(shipment.CarrierId);
        var booked = carrier != null && carrier.Features.HasFlag(CarrierFeatures.Booking) && !string.IsNullOrWhiteSpace(shipment.TrackingNumber);
        if (booked)
        {
            if (!carrier.Features.HasFlag(CarrierFeatures.Cancel))
            {
                return Result.Fail($"{carrier.Name} không cho huỷ qua API: hãy huỷ trên trang của {carrier.Name}.");
            }

            var cancelled = await carrier.Cancel(shipment, reason);
            if (!cancelled.Success)
            {
                return cancelled;
            }
        }

        return await Apply(shipment.Id, new CarrierUpdate
        {
            Status = ShipmentStatus.Cancelled,
            CarrierStatus = booked ? shipment.CarrierStatus : null,
            Description = "Nhân viên huỷ vận đơn",
            Reason = reason
        }, ShipmentEventSource.Staff, userId);
    }

    public async Task<Result> SetManualStatus(long shipmentId, ManualShipmentUpdate update, long userId)
    {
        var shipment = await _shipmentRepository.Query().FirstOrDefaultAsync(x => x.Id == shipmentId);
        if (shipment == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (shipment.CarrierId != ShippingCarriers.Manual)
        {
            return Result.Fail("Trạng thái của vận đơn này do đơn vị vận chuyển cập nhật.");
        }

        if (!Enum.IsDefined(update.Status))
        {
            return Result.Fail("Trạng thái không hợp lệ.");
        }

        if (!CanMove(shipment.Status) && update.Status != shipment.Status)
        {
            return Result.Fail($"Vận đơn đã \"{ShipmentStatuses.Label(shipment.Status).ToLowerInvariant()}\", không đổi trạng thái được nữa.");
        }

        if (!string.IsNullOrWhiteSpace(update.TrackingUrl) && !IsHttpUrl(update.TrackingUrl))
        {
            return Result.Fail("Link theo dõi phải là địa chỉ http(s) đầy đủ.");
        }

        shipment.TrackingNumber = Clean(update.TrackingNumber, 450) ?? shipment.TrackingNumber;
        shipment.TrackingUrl = Clean(update.TrackingUrl, 2048) ?? shipment.TrackingUrl;
        shipment.ServiceName = Clean(update.ServiceName, 450) ?? shipment.ServiceName;
        shipment.ShippingCost = update.ShippingCost ?? shipment.ShippingCost;
        await _shipmentRepository.SaveChangesAsync();

        return await Apply(shipment.Id, new CarrierUpdate
        {
            Status = update.Status == shipment.Status && string.IsNullOrWhiteSpace(update.Note) ? null : update.Status,
            Description = string.IsNullOrWhiteSpace(update.Note) ? null : update.Note.Trim(),
            Courier = new CourierInfo { Name = Clean(update.CourierName, 450), Phone = Clean(update.CourierPhone, 64), Vehicle = Clean(update.CourierVehicle, 450) }
        }, ShipmentEventSource.Staff, userId);
    }

    public async Task OnShipmentCreated(long shipmentId, long userId)
    {
        var settings = ShipmentSettings.Read(_configuration);
        var shipment = await _shipmentRepository.Query().FirstOrDefaultAsync(x => x.Id == shipmentId);
        if (shipment == null || !settings.SetOrderShipping)
        {
            return;
        }

        var order = await _orderRepository.Query().FirstOrDefaultAsync(x => x.Id == shipment.OrderId);
        if (order?.OrderStatus is OrderStatus.New or OrderStatus.PaymentReceived or OrderStatus.Invoiced)
        {
            await ChangeOrderStatus(order, OrderStatus.Shipping, userId, $"Tự động: đã tạo vận đơn #{shipment.Id}");
        }
    }

    public static bool IsHttpUrl(string value) =>
        Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https";

    private static bool CanMove(ShipmentStatus current) =>
        current is not (ShipmentStatus.Delivered or ShipmentStatus.Returned or ShipmentStatus.Cancelled);

    /// <param name="current">The carrier's current step (not an entry of its log): its time is often only "last updated".</param>
    private static void AddEvent(Shipment shipment, ShipmentStatus status, string carrierStatus, DateTimeOffset occurredOn, bool current,
        string description, string location, GeoPoint? point, ShipmentEventSource source, long? userId)
    {
        // The same step reported again (webhook + sync, polls without a time) is kept once.
        var same = shipment.Events.Where(x => x.Status == status && string.Equals(x.CarrierStatus, carrierStatus, StringComparison.OrdinalIgnoreCase));
        if (same.Any(x => Math.Abs((x.OccurredOn - occurredOn).TotalMinutes) < 2
            && (source is not (ShipmentEventSource.Staff or ShipmentEventSource.Shipper) || x.Description == description)))
        {
            return;
        }

        // The current step already being the newest event (from the log just added, an earlier poll or webhook) is not a new step.
        var last = shipment.Events.OrderBy(x => x.OccurredOn).ThenBy(x => x.CreatedOn).LastOrDefault();
        if (current && source is not (ShipmentEventSource.Staff or ShipmentEventSource.Shipper) && last != null && last.Status == status
            && string.Equals(last.CarrierStatus, carrierStatus, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        shipment.Events.Add(new ShipmentEvent
        {
            Shipment = shipment,
            Status = status,
            CarrierStatus = Truncate(carrierStatus, 64),
            OccurredOn = occurredOn,
            CreatedOn = DateTimeOffset.UtcNow,
            Description = Truncate(description, 1000),
            Location = Truncate(location, 450),
            Latitude = point?.Latitude,
            Longitude = point?.Longitude,
            Source = source,
            CreatedById = source is ShipmentEventSource.Staff or ShipmentEventSource.Shipper ? userId : null
        });
    }

    private async Task RecordPosition(Shipment shipment, GeoPoint point, DateTimeOffset now)
    {
        var previous = GeoPoint.Of(shipment.CourierLatitude, shipment.CourierLongitude);
        shipment.CourierLatitude = point.Latitude;
        shipment.CourierLongitude = point.Longitude;
        shipment.CourierLocatedOn = now;

        // A point every 15 m of movement (or every 5 minutes standing still) is enough to draw the route.
        var last = await _locationRepository.Query().Where(x => x.ShipmentId == shipment.Id).OrderByDescending(x => x.RecordedOn).FirstOrDefaultAsync();
        var lastPoint = last == null ? previous : new GeoPoint(last.Latitude, last.Longitude);
        if (last == null || lastPoint == null || Distance(lastPoint.Value, point) >= 15 || now - last.RecordedOn >= TimeSpan.FromMinutes(5))
        {
            _locationRepository.Add(new ShipmentLocation { ShipmentId = shipment.Id, RecordedOn = now, Latitude = point.Latitude, Longitude = point.Longitude });
        }
    }

    /// <summary>Metres between two points (haversine).</summary>
    public static double Distance(GeoPoint a, GeoPoint b)
    {
        const double R = 6371000;
        static double Rad(double degrees) => degrees * Math.PI / 180;
        var dLat = Rad(b.Latitude - a.Latitude);
        var dLon = Rad(b.Longitude - a.Longitude);
        var h = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) + Math.Cos(Rad(a.Latitude)) * Math.Cos(Rad(b.Latitude)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * R * Math.Asin(Math.Min(1, Math.Sqrt(h)));
    }

    /// <summary>Delivered: when every unit is delivered, the order moves to the configured status. Back in stock: an order left without a shipment goes back to the status it had before "shipping".</summary>
    private async Task UpdateOrder(Shipment shipment, long userId, string note)
    {
        var order = await _orderRepository.Query().Include(x => x.OrderItems).FirstOrDefaultAsync(x => x.Id == shipment.OrderId);
        if (order == null)
        {
            return;
        }

        var shipments = await _shipmentRepository.Query()
            .Where(x => x.OrderId == order.Id)
            .Select(x => new { x.Status, Quantity = x.Items.Sum(i => i.Quantity) })
            .ToListAsync();
        var counting = shipments.Where(x => ShipmentStatuses.Counts(x.Status)).ToList();

        if (shipment.Status == ShipmentStatus.Delivered)
        {
            var settings = ShipmentSettings.Read(_configuration);
            var target = settings.DeliveredOrderStatus is (int)OrderStatus.Shipped or (int)OrderStatus.Complete ? (OrderStatus?)settings.DeliveredOrderStatus : null;
            var everything = counting.Sum(x => x.Quantity) >= order.OrderItems.Sum(x => x.Quantity);
            if (target is { } status && everything && counting.All(x => x.Status == ShipmentStatus.Delivered)
                && Advanceable.Contains(order.OrderStatus) && order.OrderStatus < status)
            {
                await ChangeOrderStatus(order, status, userId, note);
            }

            return;
        }

        if (!ShipmentStatuses.Counts(shipment.Status) && order.OrderStatus == OrderStatus.Shipping && counting.Count == 0)
        {
            var before = await _orderHistoryRepository.Query()
                .Where(x => x.OrderId == order.Id && x.NewStatus == OrderStatus.Shipping)
                .OrderByDescending(x => x.CreatedOn)
                .Select(x => x.OldStatus)
                .FirstOrDefaultAsync();
            var previous = before is { } old && old != OrderStatus.Shipping ? old : OrderStatus.New;
            await ChangeOrderStatus(order, previous, userId, note);
        }
    }

    private async Task ChangeOrderStatus(Order order, OrderStatus status, long userId, string note)
    {
        var old = order.OrderStatus;
        if (old == status)
        {
            return;
        }

        order.OrderStatus = status;
        order.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _orderRepository.SaveChangesAsync();
        await _events.Publish(new OrderChanged { OrderId = order.Id, Order = order, OldStatus = old, NewStatus = status, UserId = userId, Note = note });
    }

    private static string Value(string value, string current, int max) => string.IsNullOrWhiteSpace(value) ? current : Truncate(value.Trim(), max);

    private static string Clean(string value, int max) => string.IsNullOrWhiteSpace(value) ? null : Truncate(value.Trim(), max);

    private static string Truncate(string value, int max) => value == null || value.Length <= max ? value : value[..max];
}
