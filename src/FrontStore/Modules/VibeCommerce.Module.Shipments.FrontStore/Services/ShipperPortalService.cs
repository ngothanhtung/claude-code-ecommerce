using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Shipments.Models;
using VibeCommerce.Module.Shipments.Services;

namespace VibeCommerce.Module.Shipments.FrontStore.Services;

/// <summary>
/// The shipper portal (FrontStoreWeb /shipper, Store API store/v1/shipper): a shipper account sees only the manual shipments
/// assigned to it, reports their steps (<see cref="ShipperActions"/>) and shares its position while on the road. Every call
/// checks the account again (active shipper) and the assignment, whatever the caller's authorization already did.
/// </summary>
public interface IShipperPortalService
{
    Task<Result<ShipperSummary>> GetSummary(long userId);

    /// <summary>The shipments of a tab (<see cref="ShipperTabs"/>).</summary>
    Task<Result<IList<ShipperShipmentItem>>> GetShipments(long userId, string tab);

    Task<Result<ShipperShipmentDetail>> GetShipment(long userId, long shipmentId);

    Task<Result> Report(long userId, long shipmentId, ShipperStatusInput input);

    /// <summary>Records the shipper's position on every shipment they are on the road with; returns how many.</summary>
    Task<Result<int>> ReportLocation(long userId, double latitude, double longitude);
}

public class ShipperPortalService(
    IRepository<User> userRepository,
    IRepository<Shipment> shipmentRepository,
    IShipmentTrackingService tracking,
    IShipmentAddressService addresses) : IShipperPortalService
{
    /// <summary>Event texts are Vietnamese, so amounts in them use Vietnamese separators (640.000).</summary>
    private static readonly CultureInfo VietnameseNumbers = CultureInfo.GetCultureInfo("vi-VN");

    /// <summary>Positions closer together in time are skipped (the phone may report every few seconds).</summary>
    public static readonly TimeSpan LocationInterval = TimeSpan.FromSeconds(10);

    private static readonly ShipmentStatus[] ToPickUp = [ShipmentStatus.Pending, ShipmentStatus.PickingUp];

    private static readonly ShipmentStatus[] OnTheWay = [ShipmentStatus.InTransit, ShipmentStatus.OutForDelivery, ShipmentStatus.DeliveryFailed, ShipmentStatus.Returning];

    private readonly IRepository<User> _userRepository = userRepository;
    private readonly IRepository<Shipment> _shipmentRepository = shipmentRepository;
    private readonly IShipmentTrackingService _tracking = tracking;
    private readonly IShipmentAddressService _addresses = addresses;

    public async Task<Result<ShipperSummary>> GetSummary(long userId)
    {
        var shipper = await FindShipper(userId);
        if (shipper == null)
        {
            return Result.Fail<ShipperSummary>(ShipperPortalErrors.NotShipper);
        }

        var mine = Mine(userId);
        var startOfToday = StoreTime.StartOfStoreDay(StoreTime.Today);
        var toPickUp = await mine.CountAsync(x => ToPickUp.Contains(x.Status));
        var onTheWay = await mine.CountAsync(x => OnTheWay.Contains(x.Status));
        var deliveredToday = await mine.CountAsync(x => x.Status == ShipmentStatus.Delivered && x.DeliveredOn >= startOfToday);
        var cod = await mine.Where(x => x.Status == ShipmentStatus.Delivered && x.CodAmount > 0 && x.CodTransferredOn == null)
            .GroupBy(x => 1)
            .Select(g => new { Amount = g.Sum(x => x.CodAmount), Count = g.Count() })
            .FirstOrDefaultAsync();

        return Result.Ok(new ShipperSummary(shipper.Id, shipper.FullName, shipper.Email, shipper.PhoneNumber,
            toPickUp, onTheWay, deliveredToday, cod?.Amount ?? 0, cod?.Count ?? 0));
    }

    public async Task<Result<IList<ShipperShipmentItem>>> GetShipments(long userId, string tab)
    {
        if (await FindShipper(userId) == null)
        {
            return Result.Fail<IList<ShipperShipmentItem>>(ShipperPortalErrors.NotShipper);
        }

        var query = Mine(userId);
        query = tab switch
        {
            ShipperTabs.OnTheWay => query.Where(x => OnTheWay.Contains(x.Status)).OrderBy(x => x.Status).ThenBy(x => x.CreatedOn),
            ShipperTabs.Done => query.Where(x => !ToPickUp.Contains(x.Status) && !OnTheWay.Contains(x.Status) && x.LatestUpdatedOn >= DateTimeOffset.UtcNow.AddDays(-30))
                .OrderByDescending(x => x.LatestUpdatedOn),
            _ => query.Where(x => ToPickUp.Contains(x.Status)).OrderBy(x => x.CreatedOn)
        };

        var rows = await query.Take(200)
            .Select(x => new
            {
                x.Id,
                x.OrderId,
                x.Status,
                x.Order.ShippingAddress.ContactName,
                x.Order.ShippingAddress.Phone,
                x.Order.ShippingAddress.AddressLine1,
                x.Order.ShippingAddress.AddressLine2,
                Ward = x.Order.ShippingAddress.District.Name,
                Province = x.Order.ShippingAddress.StateOrProvince.Name,
                x.CodAmount,
                Quantity = x.Items.Sum(i => i.Quantity),
                x.CreatedOn,
                x.DeliveredOn
            })
            .ToListAsync();

        return Result.Ok<IList<ShipperShipmentItem>>([.. rows.Select(x => new ShipperShipmentItem(
            x.Id, x.OrderId, (int)x.Status, ShipmentStatuses.Key(x.Status), x.ContactName, x.Phone,
            JoinAddress(x.AddressLine1, x.AddressLine2, x.Ward, x.Province), x.CodAmount, x.Quantity, x.CreatedOn, x.DeliveredOn,
            ShipmentTrackingService.ShipperMovingStatuses.Contains(x.Status)))]);
    }

    public async Task<Result<ShipperShipmentDetail>> GetShipment(long userId, long shipmentId)
    {
        if (await FindShipper(userId) == null)
        {
            return Result.Fail<ShipperShipmentDetail>(ShipperPortalErrors.NotShipper);
        }

        var shipment = await Mine(userId)
            .Include(x => x.Events)
            .Include(x => x.Items).ThenInclude(x => x.Product)
            .Include(x => x.Warehouse)
            .Include(x => x.Order)
            .FirstOrDefaultAsync(x => x.Id == shipmentId);
        if (shipment == null)
        {
            return Result.Fail<ShipperShipmentDetail>(ResultErrors.NotFound);
        }

        var destination = await _addresses.OrderDestination(shipment.OrderId);
        var warehouse = await _addresses.Warehouse(shipment.WarehouseId);
        return Result.Ok(new ShipperShipmentDetail
        {
            Id = shipment.Id,
            OrderId = shipment.OrderId,
            Status = (int)shipment.Status,
            StatusKey = ShipmentStatuses.Key(shipment.Status),
            StatusReason = shipment.StatusReason,
            TrackingNumber = shipment.TrackingNumber,
            CreatedOn = shipment.CreatedOn,
            PickedUpOn = shipment.PickedUpOn,
            DeliveredOn = shipment.DeliveredOn,
            CodAmount = shipment.CodAmount,
            CodTransferredOn = shipment.CodTransferredOn,
            RecipientName = destination?.Name,
            RecipientPhone = destination?.Phone,
            Address = destination == null ? null : JoinAddress(destination.Street, null, destination.WardName, destination.ProvinceName),
            WarehouseName = shipment.Warehouse?.Name,
            WarehouseAddress = warehouse == null ? null : JoinAddress(warehouse.Street, null, warehouse.WardName, warehouse.ProvinceName),
            WarehousePhone = warehouse?.Phone,
            Note = shipment.Note,
            OrderNote = shipment.Order?.OrderNote,
            Origin = Point(shipment.OriginLatitude, shipment.OriginLongitude),
            Destination = Point(shipment.DestinationLatitude, shipment.DestinationLongitude),
            Courier = Point(shipment.CourierLatitude, shipment.CourierLongitude),
            IsMoving = ShipmentTrackingService.ShipperMovingStatuses.Contains(shipment.Status),
            Actions = ShipperActions.From(shipment.Status),
            Items = [.. shipment.Items.Select(i => new ShipperShipmentLine(i.Product?.Name, i.Product?.Sku, i.Quantity))],
            Events = [.. shipment.Events.OrderByDescending(x => x.OccurredOn).ThenByDescending(x => x.CreatedOn)
                .Select(e => new ShipmentEventVm(e.OccurredOn, (int)e.Status, ShipmentStatuses.Key(e.Status), e.CarrierStatus, e.Description, e.Location, (int)e.Source))]
        });
    }

    public async Task<Result> Report(long userId, long shipmentId, ShipperStatusInput input)
    {
        var shipper = await FindShipper(userId);
        if (shipper == null)
        {
            return Result.Fail(ShipperPortalErrors.NotShipper);
        }

        var shipment = await Mine(userId).FirstOrDefaultAsync(x => x.Id == shipmentId);
        if (shipment == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        var action = input?.Action?.Trim().ToLowerInvariant();
        if (ShipperActions.Target(action) is not { } target || !ShipperActions.From(shipment.Status).Contains(action))
        {
            return Result.Fail(ShipperPortalErrors.ActionNotAllowed);
        }

        var note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();
        if (note?.Length > 1000)
        {
            note = note[..1000];
        }

        if (ShipperActions.NeedsReason(action) && note == null)
        {
            return Result.Fail(ShipperPortalErrors.ReasonRequired);
        }

        if (target == ShipmentStatus.Delivered && shipment.CodAmount > 0 && !input.CodCollected)
        {
            return Result.Fail(ShipperPortalErrors.CodNotConfirmed);
        }

        var point = GeoPoint.Of(input.Latitude, input.Longitude);
        var description = target == ShipmentStatus.Delivered && shipment.CodAmount > 0
            ? $"Người giao hàng {shipper.FullName}: đã giao, đã thu tiền COD {shipment.CodAmount.ToString("N0", VietnameseNumbers)}"
            : $"Người giao hàng {shipper.FullName}: {ShipmentStatuses.Label(target).ToLowerInvariant()}";
        if (!ShipperActions.NeedsReason(action) && note != null)
        {
            description += " — " + note;
        }

        return await _tracking.Apply(shipment.Id, new CarrierUpdate
        {
            Status = target,
            Description = description,
            // Reasons are shown to staff and the customer ("Không liên lạc được người nhận").
            Reason = ShipperActions.NeedsReason(action) ? note : null,
            Courier = point is { } at ? new CourierInfo { Location = at } : null
        }, ShipmentEventSource.Shipper, userId);
    }

    public async Task<Result<int>> ReportLocation(long userId, double latitude, double longitude)
    {
        if (await FindShipper(userId) == null)
        {
            return Result.Fail<int>(ShipperPortalErrors.NotShipper);
        }

        if (GeoPoint.Of(latitude, longitude) is not { } point)
        {
            return Result.Fail<int>(ShipperPortalErrors.InvalidLocation);
        }

        var due = DateTimeOffset.UtcNow - LocationInterval;
        var moving = ShipmentTrackingService.ShipperMovingStatuses;
        var ids = await Mine(userId)
            .Where(x => moving.Contains(x.Status) && (x.CourierLocatedOn == null || x.CourierLocatedOn <= due))
            .Select(x => x.Id)
            .ToListAsync();
        foreach (var id in ids)
        {
            await _tracking.Apply(id, new CarrierUpdate { Courier = new CourierInfo { Location = point } }, ShipmentEventSource.Shipper, userId);
        }

        return Result.Ok(ids.Count);
    }

    /// <summary>The manual shipments assigned to the shipper.</summary>
    private IQueryable<Shipment> Mine(long userId) =>
        _shipmentRepository.Query().Where(x => x.ShipperId == userId && x.CarrierId == ShippingCarriers.Manual);

    private Task<User> FindShipper(long userId) =>
        _userRepository.Query().FirstOrDefaultAsync(x => x.Id == userId && x.AccountType == AccountType.Shipper && x.IsActive && !x.IsDeleted);

    private static MapPoint Point(double? latitude, double? longitude) =>
        GeoPoint.Of(latitude, longitude) is { } p ? new MapPoint(p.Latitude, p.Longitude) : null;

    private static string JoinAddress(params string[] parts) =>
        string.Join(", ", parts.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()));
}
