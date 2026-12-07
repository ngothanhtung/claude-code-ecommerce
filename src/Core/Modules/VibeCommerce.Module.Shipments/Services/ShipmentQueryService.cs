using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Shipments.Models;

namespace VibeCommerce.Module.Shipments.Services;

public sealed record MapPoint(double Latitude, double Longitude);

public sealed record CourierVm(string Name, string Phone, string Vehicle, string PhotoUrl, MapPoint Location, DateTimeOffset? LocatedOn);

public sealed record ShipmentEventVm(DateTimeOffset OccurredOn, int Status, string StatusKey, string CarrierStatus, string Description, string Location, int Source);

public sealed record ShipmentItemLine(long ProductId, string ProductName, string ProductSku, int Quantity);

/// <summary>Map settings for the tracking maps (tiles are OpenStreetMap unless configured).</summary>
public sealed record MapSettingsVm(string TileUrl, string Attribution, bool CanGeocode);

/// <summary>A shipment's journey for tracking pages (back office and the customer's order page).</summary>
public sealed class ShipmentTrackingVm
{
    public long Id { get; init; }

    public long OrderId { get; init; }

    public string CarrierId { get; init; }

    public string CarrierName { get; init; }

    public string ServiceName { get; init; }

    public string TrackingNumber { get; init; }

    public string TrackingUrl { get; init; }

    public int Status { get; init; }

    /// <summary>English UI-string key of the status (storefronts translate it).</summary>
    public string StatusKey { get; init; }

    public string CarrierStatus { get; init; }

    public string StatusReason { get; init; }

    public bool IsFinal { get; init; }

    /// <summary>The driver is shown on the map and the page should refresh.</summary>
    public bool IsLive { get; init; }

    public DateTimeOffset CreatedOn { get; init; }

    public DateTimeOffset? ExpectedDeliveryOn { get; init; }

    public DateTimeOffset? PickedUpOn { get; init; }

    public DateTimeOffset? DeliveredOn { get; init; }

    public CourierVm Courier { get; init; }

    public MapPoint Origin { get; init; }

    public MapPoint Destination { get; init; }

    /// <summary>The driver's recorded positions, oldest first.</summary>
    public IList<MapPoint> Route { get; init; } = [];

    /// <summary>Newest first.</summary>
    public IList<ShipmentEventVm> Events { get; init; } = [];

    public IList<ShipmentItemLine> Items { get; init; } = [];
}

/// <summary>Reads of shipments for tracking pages.</summary>
public interface IShipmentQueryService
{
    Task<ShipmentTrackingVm> GetTracking(long shipmentId);

    /// <summary>The shipments of a customer's order (null when the order is not theirs).</summary>
    Task<IList<ShipmentTrackingVm>> GetForCustomer(long orderId, long customerId);

    MapSettingsVm GetMapSettings();
}

public class ShipmentQueryService(
    IRepository<Shipment> shipmentRepository,
    IRepository<ShipmentLocation> locationRepository,
    IRepository<Order> orderRepository,
    IShippingCarrierRegistry carriers,
    IShipmentTrackingService tracking,
    IGeocoder geocoder,
    IConfiguration configuration) : IShipmentQueryService
{
    private readonly IRepository<Shipment> _shipmentRepository = shipmentRepository;
    private readonly IRepository<ShipmentLocation> _locationRepository = locationRepository;
    private readonly IRepository<Order> _orderRepository = orderRepository;
    private readonly IShippingCarrierRegistry _carriers = carriers;
    private readonly IShipmentTrackingService _tracking = tracking;
    private readonly IGeocoder _geocoder = geocoder;
    private readonly IConfiguration _configuration = configuration;

    public MapSettingsVm GetMapSettings()
    {
        var settings = ShipmentSettings.Read(_configuration);
        return new MapSettingsVm(settings.MapTileUrl, settings.MapAttribution, _geocoder.IsEnabled);
    }

    public async Task<ShipmentTrackingVm> GetTracking(long shipmentId) =>
        (await Load(_shipmentRepository.Query().Where(x => x.Id == shipmentId))).FirstOrDefault();

    public async Task<IList<ShipmentTrackingVm>> GetForCustomer(long orderId, long customerId)
    {
        // A customer's order is the top-level one; vendor sub-orders carry their own shipments.
        var owns = await _orderRepository.Query().AnyAsync(x => x.Id == orderId && x.CustomerId == customerId && x.ParentId == null);
        if (!owns)
        {
            return null;
        }

        return await Load(_shipmentRepository.Query().Where(x => x.OrderId == orderId || x.Order.ParentId == orderId));
    }

    private async Task<IList<ShipmentTrackingVm>> Load(IQueryable<Shipment> query)
    {
        var shipments = await query.Include(x => x.Events).Include(x => x.Items).ThenInclude(x => x.Product).OrderBy(x => x.Id).ToListAsync();
        if (shipments.Count == 0)
        {
            return [];
        }

        var ids = shipments.Select(x => x.Id).ToList();
        var routes = (await _locationRepository.Query().Where(x => ids.Contains(x.ShipmentId)).OrderBy(x => x.RecordedOn)
            .Select(x => new { x.ShipmentId, x.Latitude, x.Longitude }).ToListAsync())
            .GroupBy(x => x.ShipmentId)
            .ToDictionary(g => g.Key, g => g.Select(x => new MapPoint(x.Latitude, x.Longitude)).ToList());

        return [.. shipments.Select(s =>
        {
            var live = _tracking.IsLive(s);
            var courierPoint = GeoPoint.Of(s.CourierLatitude, s.CourierLongitude);
            var hasCourier = !string.IsNullOrWhiteSpace(s.CourierName) || !string.IsNullOrWhiteSpace(s.CourierPhone) || courierPoint != null;
            return new ShipmentTrackingVm
            {
                Id = s.Id,
                OrderId = s.OrderId,
                CarrierId = s.CarrierId,
                CarrierName = _carriers.Find(s.CarrierId)?.Name ?? s.CarrierId,
                ServiceName = s.ServiceName,
                TrackingNumber = s.TrackingNumber,
                TrackingUrl = s.TrackingUrl,
                Status = (int)s.Status,
                StatusKey = ShipmentStatuses.Key(s.Status),
                CarrierStatus = s.CarrierStatus,
                StatusReason = s.StatusReason,
                IsFinal = ShipmentStatuses.IsFinal(s.Status),
                IsLive = live,
                CreatedOn = s.CreatedOn,
                ExpectedDeliveryOn = s.ExpectedDeliveryOn,
                PickedUpOn = s.PickedUpOn,
                DeliveredOn = s.DeliveredOn,
                // Driver details only matter while the parcel is on its way.
                Courier = hasCourier && !ShipmentStatuses.IsFinal(s.Status)
                    ? new CourierVm(s.CourierName, s.CourierPhone, s.CourierVehicle, s.CourierPhotoUrl,
                        courierPoint is { } p ? new MapPoint(p.Latitude, p.Longitude) : null, s.CourierLocatedOn)
                    : hasCourier ? new CourierVm(s.CourierName, null, s.CourierVehicle, null, null, null) : null,
                Origin = GeoPoint.Of(s.OriginLatitude, s.OriginLongitude) is { } o ? new MapPoint(o.Latitude, o.Longitude) : null,
                Destination = GeoPoint.Of(s.DestinationLatitude, s.DestinationLongitude) is { } d ? new MapPoint(d.Latitude, d.Longitude) : null,
                Route = routes.GetValueOrDefault(s.Id) ?? [],
                Events = [.. s.Events.OrderByDescending(x => x.OccurredOn).ThenByDescending(x => x.CreatedOn)
                    .Select(e => new ShipmentEventVm(e.OccurredOn, (int)e.Status, ShipmentStatuses.Key(e.Status), e.CarrierStatus, e.Description, e.Location, (int)e.Source))],
                Items = [.. s.Items.Select(i => new ShipmentItemLine(i.ProductId, i.Product?.Name, i.Product?.Sku, i.Quantity))]
            };
        })];
    }
}
