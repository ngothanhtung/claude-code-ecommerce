using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MockQueryable.Moq;
using Moq;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Shipments.FrontStore.Services;
using VibeCommerce.Module.Shipments.Models;
using VibeCommerce.Module.Shipments.Services;
using Xunit;

namespace VibeCommerce.Module.Shipments.Tests;

public class ShipperPortalServiceTests
{
    private const long ShipperId = 41;
    private const long OtherShipperId = 42;

    private readonly List<User> _users = [];
    private readonly List<Shipment> _shipments = [];
    private readonly Mock<IShipmentTrackingService> _tracking = new();
    private readonly List<(long ShipmentId, CarrierUpdate Update, ShipmentEventSource Source, long? UserId)> _applied = [];
    private long _nextId = 900;

    public ShipperPortalServiceTests()
    {
        _users.Add(User(ShipperId, AccountType.Shipper));
        _users.Add(User(OtherShipperId, AccountType.Shipper));
        _tracking.Setup(x => x.Apply(It.IsAny<long>(), It.IsAny<CarrierUpdate>(), It.IsAny<ShipmentEventSource>(), It.IsAny<long?>()))
            .Callback<long, CarrierUpdate, ShipmentEventSource, long?>((id, update, source, user) => _applied.Add((id, update, source, user)))
            .ReturnsAsync(Result.Ok());
    }

    private static void SetId(EntityBaseWithTypedId<long> entity, long id) =>
        typeof(EntityBaseWithTypedId<long>).GetProperty(nameof(EntityBase.Id))!.SetValue(entity, id);

    private static User User(long id, AccountType type, bool active = true)
    {
        return new User { Id = id, AccountType = type, IsActive = active, FullName = "Người giao " + id, Email = $"s{id}@example.test" };
    }

    private static IRepository<T> Repository<T>(List<T> list) where T : class, IEntityWithTypedId<long>
    {
        var repository = new Mock<IRepository<T>>();
        repository.Setup(r => r.Query()).Returns(() => list.ToList().BuildMock());
        return repository.Object;
    }

    private ShipperPortalService CreateService() =>
        new(Repository(_users), Repository(_shipments), _tracking.Object, new Mock<IShipmentAddressService>().Object);

    private Shipment AddShipment(ShipmentStatus status, long? shipperId = ShipperId, string carrierId = ShippingCarriers.Manual, decimal cod = 0)
    {
        var order = new Order
        {
            ShippingAddress = new OrderAddress { ContactName = "Khách", AddressLine1 = "1 Lê Lợi", District = new District { Name = "Bến Thành" }, StateOrProvince = new StateOrProvince { Name = "TP.HCM" } }
        };
        var shipment = new Shipment { CarrierId = carrierId, ShipperId = shipperId, Status = status, CodAmount = cod, CreatedOn = DateTimeOffset.UtcNow, Order = order };
        SetId(shipment, _nextId++);
        _shipments.Add(shipment);
        return shipment;
    }

    [Theory]
    [InlineData(AccountType.Customer, true)]
    [InlineData(AccountType.Staff, true)]
    [InlineData(AccountType.Vendor, true)]
    [InlineData(AccountType.Shipper, false)]
    public async Task Only_an_active_shipper_account_uses_the_portal(AccountType type, bool active)
    {
        // A shipper that is locked fails like any other account type.
        _users.Add(User(77, type, active));
        var shipment = AddShipment(ShipmentStatus.Pending, shipperId: 77);

        var service = CreateService();
        Assert.Equal(ShipperPortalErrors.NotShipper, (await service.GetSummary(77)).Error);
        Assert.Equal(ShipperPortalErrors.NotShipper, (await service.GetShipments(77, ShipperTabs.ToPickUp)).Error);
        Assert.Equal(ShipperPortalErrors.NotShipper, (await service.Report(77, shipment.Id, new ShipperStatusInput { Action = ShipperActions.PickedUp })).Error);
        Assert.Equal(ShipperPortalErrors.NotShipper, (await service.ReportLocation(77, 10.7, 106.7)).Error);
        Assert.Empty(_applied);
    }

    [Fact]
    public async Task A_shipper_never_reaches_shipments_of_another_shipper_or_of_a_carrier()
    {
        var others = AddShipment(ShipmentStatus.Pending, shipperId: OtherShipperId);
        var unassigned = AddShipment(ShipmentStatus.Pending, shipperId: null);
        var ghn = AddShipment(ShipmentStatus.Pending, carrierId: ShippingCarriers.Ghn);
        var service = CreateService();

        foreach (var shipment in new[] { others, unassigned, ghn })
        {
            Assert.Equal(ResultErrors.NotFound, (await service.Report(ShipperId, shipment.Id, new ShipperStatusInput { Action = ShipperActions.PickedUp })).Error);
        }

        Assert.Empty(_applied);
        var list = await service.GetShipments(ShipperId, ShipperTabs.ToPickUp);
        Assert.True(list.Success);
        Assert.DoesNotContain(list.Value, x => x.Id == others.Id || x.Id == unassigned.Id);
    }

    [Theory]
    [InlineData(ShipmentStatus.Pending, ShipperActions.Delivered)]
    [InlineData(ShipmentStatus.Pending, ShipperActions.Returning)]
    [InlineData(ShipmentStatus.OutForDelivery, ShipperActions.PickedUp)]
    [InlineData(ShipmentStatus.Delivered, ShipperActions.Failed)]
    [InlineData(ShipmentStatus.Cancelled, ShipperActions.OutForDelivery)]
    [InlineData(ShipmentStatus.Returning, ShipperActions.Delivered)]
    [InlineData(ShipmentStatus.InTransit, "returned")]
    public async Task Steps_follow_the_shipment_status(ShipmentStatus status, string action)
    {
        var shipment = AddShipment(status);
        var result = await CreateService().Report(ShipperId, shipment.Id, new ShipperStatusInput { Action = action, Note = "x", CodCollected = true });

        Assert.Equal(ShipperPortalErrors.ActionNotAllowed, result.Error);
        Assert.Empty(_applied);
    }

    [Theory]
    [InlineData(ShipmentStatus.OutForDelivery, ShipperActions.Failed)]
    [InlineData(ShipmentStatus.DeliveryFailed, ShipperActions.Returning)]
    public async Task Failing_or_bringing_back_needs_a_reason_shown_as_the_status_reason(ShipmentStatus status, string action)
    {
        var shipment = AddShipment(status);
        var service = CreateService();

        Assert.Equal(ShipperPortalErrors.ReasonRequired, (await service.Report(ShipperId, shipment.Id, new ShipperStatusInput { Action = action, Note = "  " })).Error);
        Assert.True((await service.Report(ShipperId, shipment.Id, new ShipperStatusInput { Action = action, Note = "Không liên lạc được người nhận" })).Success);

        var applied = Assert.Single(_applied);
        Assert.Equal("Không liên lạc được người nhận", applied.Update.Reason);
        Assert.Equal(ShipmentEventSource.Shipper, applied.Source);
        Assert.Equal(ShipperId, applied.UserId);
    }

    [Fact]
    public async Task Delivering_a_cash_on_delivery_parcel_needs_the_cash_confirmed()
    {
        var shipment = AddShipment(ShipmentStatus.OutForDelivery, cod: 350_000);
        var service = CreateService();

        Assert.Equal(ShipperPortalErrors.CodNotConfirmed,
            (await service.Report(ShipperId, shipment.Id, new ShipperStatusInput { Action = ShipperActions.Delivered })).Error);
        Assert.Empty(_applied);

        Assert.True((await service.Report(ShipperId, shipment.Id,
            new ShipperStatusInput { Action = ShipperActions.Delivered, CodCollected = true, Latitude = 10.77, Longitude = 106.70 })).Success);
        var applied = Assert.Single(_applied);
        Assert.Equal(ShipmentStatus.Delivered, applied.Update.Status);
        Assert.Equal(new GeoPoint(10.77, 106.70), applied.Update.Courier?.Location);
    }

    [Fact]
    public async Task A_paid_parcel_is_delivered_without_a_cash_confirmation()
    {
        var shipment = AddShipment(ShipmentStatus.InTransit);
        Assert.True((await CreateService().Report(ShipperId, shipment.Id, new ShipperStatusInput { Action = ShipperActions.Delivered })).Success);
        Assert.Equal(ShipmentStatus.Delivered, Assert.Single(_applied).Update.Status);
    }

    [Fact]
    public async Task Positions_go_to_the_shipments_on_the_road_at_most_every_few_seconds()
    {
        var waiting = AddShipment(ShipmentStatus.Pending);
        var moving = AddShipment(ShipmentStatus.OutForDelivery);
        var justLocated = AddShipment(ShipmentStatus.InTransit);
        justLocated.CourierLocatedOn = DateTimeOffset.UtcNow.AddSeconds(-2);
        var delivered = AddShipment(ShipmentStatus.Delivered);
        var others = AddShipment(ShipmentStatus.OutForDelivery, shipperId: OtherShipperId);

        var result = await CreateService().ReportLocation(ShipperId, 10.78, 106.70);

        Assert.True(result.Success);
        Assert.Equal(1, result.Value);
        Assert.Equal(moving.Id, Assert.Single(_applied).ShipmentId);
        Assert.DoesNotContain(_applied, x => x.ShipmentId == waiting.Id || x.ShipmentId == delivered.Id || x.ShipmentId == others.Id);
        Assert.Equal(ShipperPortalErrors.InvalidLocation, (await CreateService().ReportLocation(ShipperId, 200, 106.70)).Error);
    }
}
