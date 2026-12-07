using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using MockQueryable.Moq;
using Moq;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Orders.Events;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;
using VibeCommerce.Module.Shipments.Models;
using VibeCommerce.Module.Shipments.Services;
using Xunit;

namespace VibeCommerce.Module.Shipments.Tests;

public class ShipmentTrackingServiceTests
{
    private readonly List<Shipment> _shipments = [];
    private readonly List<ShipmentLocation> _locations = [];
    private readonly List<Order> _orders = [];
    private readonly List<OrderHistory> _history = [];
    private readonly Mock<IOrderStockService> _orderStock = new();
    private readonly Mock<IDomainEventPublisher> _events = new();
    private long _nextId = 500;

    private static void SetId(EntityBaseWithTypedId<long> entity, long id) =>
        typeof(EntityBaseWithTypedId<long>).GetProperty(nameof(EntityBase.Id))!.SetValue(entity, id);

    private IRepository<T> Repository<T>(List<T> list) where T : EntityBase
    {
        var repository = new Mock<IRepository<T>>();
        repository.Setup(r => r.Query()).Returns(() => list.ToList().BuildMock());
        repository.Setup(r => r.Add(It.IsAny<T>())).Callback<T>(x =>
        {
            SetId(x, _nextId++);
            list.Add(x);
        });
        repository.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);
        repository.Setup(r => r.BeginTransaction()).Returns(new Mock<IDbContextTransaction>().Object);
        return repository.Object;
    }

    private ShipmentTrackingService CreateService(int deliveredOrderStatus = 60)
    {
        var grab = new Mock<IShippingCarrier>();
        grab.Setup(x => x.Id).Returns(ShippingCarriers.Grab);
        grab.Setup(x => x.Features).Returns(CarrierFeatures.Booking | CarrierFeatures.LiveLocation | CarrierFeatures.Webhook);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string> { ["Shipments.DeliveredOrderStatus"] = deliveredOrderStatus.ToString() })
            .Build();
        _orderStock.Setup(x => x.ReturnShipment(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<string>(), It.IsAny<long?>())).ReturnsAsync(Result.Ok());
        return new ShipmentTrackingService(Repository(_shipments), Repository(_locations), Repository(_orders), Repository(_history),
            new ShippingCarrierRegistry([new ManualCarrier(), grab.Object]), _orderStock.Object, _events.Object, configuration,
            NullLogger<ShipmentTrackingService>.Instance);
    }

    private Shipment AddShipment(int orderedQuantity, int shippedQuantity, OrderStatus orderStatus = OrderStatus.Shipping)
    {
        var order = new Order { OrderStatus = orderStatus };
        SetId(order, _nextId++);
        order.OrderItems.Add(new OrderItem { Quantity = orderedQuantity, Order = order });
        _orders.Add(order);
        var shipment = new Shipment
        {
            OrderId = order.Id,
            CarrierId = ShippingCarriers.Grab,
            TrackingNumber = "IN-1",
            Status = ShipmentStatus.Pending,
            CreatedOn = DateTimeOffset.UtcNow.AddHours(-1),
            CreatedById = 7
        };
        SetId(shipment, _nextId++);
        shipment.Items.Add(new ShipmentItem { Quantity = shippedQuantity, Shipment = shipment });
        _shipments.Add(shipment);
        return shipment;
    }

    [Fact]
    public async Task Driver_updates_move_the_status_record_the_route_and_keep_one_event_per_step()
    {
        var shipment = AddShipment(1, 1);
        var service = CreateService();
        var update = new CarrierUpdate
        {
            TrackingNumber = "IN-1",
            CarrierStatus = "IN_DELIVERY",
            Status = ShipmentStatus.OutForDelivery,
            Courier = new CourierInfo { Name = "Trần B", Location = new GeoPoint(10.7769, 106.7009) }
        };

        Assert.True((await service.Apply(shipment.Id, update, ShipmentEventSource.Webhook)).Success);
        update.Courier.Location = new GeoPoint(10.7800, 106.7009);
        Assert.True((await service.Apply(shipment.Id, update, ShipmentEventSource.Sync)).Success);

        Assert.Equal(ShipmentStatus.OutForDelivery, shipment.Status);
        Assert.Single(shipment.Events);
        Assert.Equal("Trần B", shipment.CourierName);
        Assert.Equal(10.78, shipment.CourierLatitude);
        Assert.Equal(2, _locations.Count);
        Assert.True(service.IsLive(shipment));
        _orderStock.Verify(x => x.ReturnShipment(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<string>(), It.IsAny<long?>()), Times.Never);
    }

    [Fact]
    public async Task The_current_step_already_in_the_carrier_log_is_kept_once_and_pickup_takes_the_log_time()
    {
        var shipment = AddShipment(1, 1);
        var service = CreateService();
        var picked = new DateTimeOffset(2026, 12, 7, 6, 30, 0, TimeSpan.Zero);
        var delivering = new DateTimeOffset(2026, 12, 7, 8, 0, 0, TimeSpan.Zero);
        var update = new CarrierUpdate
        {
            CarrierStatus = "delivering",
            Status = ShipmentStatus.OutForDelivery,
            // GHN's "updated_date" moves on with any change of the order, later than the step itself.
            OccurredOn = delivering.AddHours(2),
            History =
            {
                new CarrierHistoryEntry("picked", ShipmentStatus.InTransit, picked, "GHN: đã lấy hàng", null),
                new CarrierHistoryEntry("delivering", ShipmentStatus.OutForDelivery, delivering, "GHN: đang giao hàng", null)
            }
        };

        Assert.True((await service.Apply(shipment.Id, update, ShipmentEventSource.Sync)).Success);
        Assert.True((await service.Apply(shipment.Id, update, ShipmentEventSource.Sync)).Success);

        Assert.Equal(2, shipment.Events.Count);
        Assert.Equal(delivering, Assert.Single(shipment.Events, x => x.Status == ShipmentStatus.OutForDelivery).OccurredOn);
        Assert.Equal(picked, shipment.PickedUpOn);
    }

    [Fact]
    public async Task A_delivery_reported_with_an_earlier_time_than_the_last_step_still_finishes_the_shipment()
    {
        var shipment = AddShipment(1, 1);
        var service = CreateService();
        var now = DateTimeOffset.UtcNow;
        await service.Apply(shipment.Id, new CarrierUpdate
        {
            Status = ShipmentStatus.InTransit,
            CarrierStatus = "PENDING_DROP_OFF",
            History = { new CarrierHistoryEntry("PENDING_DROP_OFF", ShipmentStatus.InTransit, now.AddMinutes(3), "Grab: tài xế đã lấy hàng, đang đi giao", null) }
        }, ShipmentEventSource.Sync);

        await service.Apply(shipment.Id, new CarrierUpdate { Status = ShipmentStatus.Delivered, CarrierStatus = "COMPLETED", OccurredOn = now }, ShipmentEventSource.Webhook);

        Assert.Equal(ShipmentStatus.Delivered, shipment.Status);
        Assert.Equal("COMPLETED", shipment.CarrierStatus);
        Assert.Equal(now, shipment.DeliveredOn);
    }

    [Fact]
    public async Task Delivering_every_unit_moves_the_order_on()
    {
        var shipment = AddShipment(2, 2);
        var service = CreateService(deliveredOrderStatus: 70);

        await service.Apply(shipment.Id, new CarrierUpdate { Status = ShipmentStatus.Delivered, CarrierStatus = "COMPLETED" }, ShipmentEventSource.Webhook);

        Assert.Equal(ShipmentStatus.Delivered, shipment.Status);
        Assert.NotNull(shipment.DeliveredOn);
        Assert.Equal(OrderStatus.Complete, _orders[0].OrderStatus);
        _events.Verify(x => x.Publish(It.Is<OrderChanged>(e => e.NewStatus == OrderStatus.Complete && e.UserId == 7)), Times.Once);
    }

    [Fact]
    public async Task A_partial_delivery_leaves_the_order_as_it_is()
    {
        var shipment = AddShipment(3, 1);

        await CreateService().Apply(shipment.Id, new CarrierUpdate { Status = ShipmentStatus.Delivered }, ShipmentEventSource.Webhook);

        Assert.Equal(OrderStatus.Shipping, _orders[0].OrderStatus);
    }

    [Fact]
    public async Task A_cancelled_shipment_goes_back_into_stock_once_and_the_order_back_to_its_previous_status()
    {
        var shipment = AddShipment(1, 1);
        _history.Add(new OrderHistory { OrderId = shipment.OrderId, OldStatus = OrderStatus.PaymentReceived, NewStatus = OrderStatus.Shipping, CreatedOn = DateTimeOffset.UtcNow.AddHours(-1) });
        var service = CreateService();
        var cancelled = new CarrierUpdate { Status = ShipmentStatus.Cancelled, CarrierStatus = "CANCELED", Reason = "Không tìm được tài xế" };

        await service.Apply(shipment.Id, cancelled, ShipmentEventSource.Webhook);
        await service.Apply(shipment.Id, cancelled, ShipmentEventSource.Sync);

        Assert.Equal(ShipmentStatus.Cancelled, shipment.Status);
        Assert.Equal("Không tìm được tài xế", shipment.StatusReason);
        Assert.NotNull(shipment.RestockedOn);
        _orderStock.Verify(x => x.ReturnShipment(shipment.OrderId, shipment.Id, It.IsAny<string>(), It.IsAny<long?>()), Times.Once);
        Assert.Equal(OrderStatus.PaymentReceived, _orders[0].OrderStatus);
    }

    [Fact]
    public async Task A_late_update_does_not_reopen_a_delivered_shipment()
    {
        var shipment = AddShipment(1, 1, OrderStatus.Complete);
        var service = CreateService();
        await service.Apply(shipment.Id, new CarrierUpdate { Status = ShipmentStatus.Delivered, OccurredOn = DateTimeOffset.UtcNow }, ShipmentEventSource.Webhook);

        await service.Apply(shipment.Id, new CarrierUpdate { Status = ShipmentStatus.OutForDelivery, OccurredOn = DateTimeOffset.UtcNow.AddMinutes(5) }, ShipmentEventSource.Webhook);

        Assert.Equal(ShipmentStatus.Delivered, shipment.Status);
        Assert.False(service.IsLive(shipment));
    }
}
