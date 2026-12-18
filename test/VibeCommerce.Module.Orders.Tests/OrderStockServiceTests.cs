using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Storage;
using MockQueryable.Moq;
using Moq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Inventory.Services;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;
using Xunit;

namespace VibeCommerce.Module.Orders.Tests;

public class OrderStockServiceTests
{
    private readonly List<Order> _orders = [];
    private readonly List<OrderItem> _items = [];
    private readonly List<StockReservation> _reservations = [];
    private readonly List<StockMovement> _movements = [];
    private readonly List<Stock> _stocks = [];
    private readonly List<Warehouse> _warehouses = [];
    private readonly List<Product> _products = [];
    private readonly List<ProductComponent> _components = [];
    private long _nextId = 1000;

    private static void SetId(EntityBaseWithTypedId<long> entity, long id) =>
        typeof(EntityBaseWithTypedId<long>).GetProperty(nameof(EntityBase.Id))!.SetValue(entity, id);

    private IRepository<T> Repository<T>(List<T> list) where T : EntityBase
    {
        var repository = new Mock<IRepository<T>>();
        repository.Setup(r => r.Query()).Returns(() => list.ToList().BuildMock());
        repository.Setup(r => r.Add(It.IsAny<T>())).Callback<T>(x =>
        {
            if (x.Id == 0)
            {
                SetId(x, _nextId++);
            }

            list.Add(x);
        });
        repository.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);
        repository.Setup(r => r.BeginTransaction()).Returns(new Mock<IDbContextTransaction>().Object);
        return repository.Object;
    }

    private OrderStockService CreateService()
    {
        var store = new Mock<IInventoryStore>();
        store.Setup(x => x.BeginTransaction()).ReturnsAsync(new Mock<IInventoryTransaction>().Object);
        var inventory = new InventoryService(Repository(_stocks), Repository(_products), Repository(_warehouses), Repository(_movements),
            Repository(_components), store.Object, new Mock<IDomainEventPublisher>().Object);
        return new OrderStockService(Repository(_orders), Repository(_items), Repository(_reservations), Repository(_movements), Repository(_stocks),
            Repository(_warehouses), Repository(_products), inventory);
    }

    private Warehouse AddWarehouse(long id, int priority)
    {
        var warehouse = new Warehouse(id) { Name = $"W{id}", Priority = priority, IsActive = true };
        _warehouses.Add(warehouse);
        return warehouse;
    }

    private Product AddProduct(long id)
    {
        var product = new Product { Name = $"P{id}", StockTrackingIsEnabled = true };
        SetId(product, id);
        _products.Add(product);
        return product;
    }

    private void AddStock(long warehouseId, long productId, int quantity, decimal cost = 100)
    {
        var stock = new Stock { WarehouseId = warehouseId, ProductId = productId, Quantity = quantity, AverageCost = cost };
        SetId(stock, _nextId++);
        _stocks.Add(stock);
    }

    private Order AddOrder(params (long ProductId, int Quantity)[] lines)
    {
        var order = new Order { OrderStatus = OrderStatus.New };
        SetId(order, _nextId++);
        foreach (var (productId, quantity) in lines)
        {
            var item = new OrderItem { ProductId = productId, Product = _products.First(x => x.Id == productId), Quantity = quantity, Order = order };
            SetId(item, _nextId++);
            order.OrderItems.Add(item);
            _items.Add(item);
        }

        _orders.Add(order);
        return order;
    }

    private Stock StockOf(long warehouseId, long productId) => _stocks.First(x => x.WarehouseId == warehouseId && x.ProductId == productId);

    [Fact]
    public async Task Reserves_in_the_first_warehouse_by_priority_that_has_everything()
    {
        AddWarehouse(1, priority: 1);
        AddWarehouse(2, priority: 2);
        AddProduct(10);
        AddStock(1, 10, quantity: 2);
        AddStock(2, 10, quantity: 5);
        var order = AddOrder((10, 3));

        var result = await CreateService().Reserve(order);

        Assert.True(result.Success);
        Assert.Equal(0, StockOf(1, 10).ReservedQuantity);
        Assert.Equal(3, StockOf(2, 10).ReservedQuantity);
        Assert.Equal(4, _products[0].StockQuantity);
        Assert.Single(_reservations);
        Assert.Equal(StockMovementType.Reserve, _movements.Single().Type);
    }

    [Fact]
    public async Task Holds_the_whole_order_in_one_warehouse_when_one_has_everything()
    {
        AddWarehouse(1, priority: 1);
        AddWarehouse(2, priority: 2);
        AddProduct(10);
        AddProduct(11);
        AddStock(1, 10, quantity: 5);
        AddStock(2, 10, quantity: 5);
        AddStock(2, 11, quantity: 5);
        var order = AddOrder((10, 2), (11, 1));

        Assert.True((await CreateService().Reserve(order)).Success);

        // Warehouse 1 has the first line but not the second: the order is held in warehouse 2, not split.
        Assert.Equal(0, StockOf(1, 10).ReservedQuantity);
        Assert.Equal(2, StockOf(2, 10).ReservedQuantity);
        Assert.Equal(1, StockOf(2, 11).ReservedQuantity);
    }

    [Fact]
    public async Task Splits_the_reservation_when_no_warehouse_has_everything_and_fails_when_short()
    {
        AddWarehouse(1, priority: 1);
        AddWarehouse(2, priority: 2);
        AddProduct(10);
        AddStock(1, 10, quantity: 2);
        AddStock(2, 10, quantity: 2);
        var service = CreateService();

        Assert.True((await service.Reserve(AddOrder((10, 3)))).Success);
        Assert.Equal(2, StockOf(1, 10).ReservedQuantity);
        Assert.Equal(1, StockOf(2, 10).ReservedQuantity);

        var failed = await service.Reserve(AddOrder((10, 2)));
        Assert.False(failed.Success);
        Assert.Contains("only 1 items", failed.Error);
    }

    [Fact]
    public async Task Shipping_takes_out_what_is_held_and_canceling_releases_the_rest()
    {
        AddWarehouse(1, priority: 1);
        AddProduct(10);
        AddStock(1, 10, quantity: 10);
        var order = AddOrder((10, 4));
        var service = CreateService();
        await service.Reserve(order);

        Assert.True((await service.Ship(order.Id, 1, [new ShipLine(order.OrderItems[0].Id, 3)], shipmentId: 77, userId: null)).Success);
        Assert.Equal(7, StockOf(1, 10).Quantity);
        Assert.Equal(1, StockOf(1, 10).ReservedQuantity);

        Assert.True((await service.Release(order.Id, null, "cancel")).Success);
        Assert.Equal(0, StockOf(1, 10).ReservedQuantity);
        Assert.Equal(7, _products[0].StockQuantity);
        var row = _reservations.Single();
        Assert.Equal(0, row.Quantity);
        Assert.Equal(3, row.IssuedQuantity);
    }

    [Fact]
    public async Task A_cancelled_shipment_comes_back_at_its_cost_and_is_held_again_once()
    {
        AddWarehouse(1, priority: 1);
        AddProduct(10);
        AddStock(1, 10, quantity: 10, cost: 100);
        var order = AddOrder((10, 4));
        var service = CreateService();
        await service.Reserve(order);
        Assert.True((await service.Ship(order.Id, 1, [new ShipLine(order.OrderItems[0].Id, 3)], shipmentId: 77, userId: null)).Success);
        StockOf(1, 10).AverageCost = 150;

        Assert.True((await service.ReturnShipment(order.Id, 77, "GHN huỷ", userId: null)).Success);

        // Back on hand, held again for the open order, valued at the cost it left with.
        Assert.Equal(10, StockOf(1, 10).Quantity);
        Assert.Equal(4, StockOf(1, 10).ReservedQuantity);
        var back = _movements.Single(x => x.Type == StockMovementType.ShipmentReturn);
        Assert.Equal(3, back.Quantity);
        Assert.Equal(3, back.ReservedChange);
        Assert.Equal(100, back.UnitCost);
        var row = _reservations.Single();
        Assert.Equal(4, row.Quantity);
        Assert.Equal(0, row.IssuedQuantity);

        // A second call (webhook and sync for the same parcel) changes nothing.
        Assert.True((await service.ReturnShipment(order.Id, 77, "again", userId: null)).Success);
        Assert.Single(_movements.Where(x => x.Type == StockMovementType.ShipmentReturn));
        Assert.Equal(10, StockOf(1, 10).Quantity);
    }

    [Fact]
    public async Task A_returned_shipment_of_a_cancelled_order_is_not_held_again()
    {
        AddWarehouse(1, priority: 1);
        AddProduct(10);
        AddStock(1, 10, quantity: 5);
        var order = AddOrder((10, 2));
        var service = CreateService();
        await service.Reserve(order);
        await service.Ship(order.Id, 1, [new ShipLine(order.OrderItems[0].Id, 2)], shipmentId: 9, userId: null);
        order.OrderStatus = OrderStatus.Canceled;

        Assert.True((await service.ReturnShipment(order.Id, 9, "hoàn", userId: null)).Success);

        Assert.Equal(5, StockOf(1, 10).Quantity);
        Assert.Equal(0, StockOf(1, 10).ReservedQuantity);
        Assert.Equal(5, _products[0].StockQuantity);
    }

    [Fact]
    public async Task Shipping_from_another_warehouse_releases_the_hold_there()
    {
        AddWarehouse(1, priority: 1);
        AddWarehouse(2, priority: 2);
        AddProduct(10);
        AddStock(1, 10, quantity: 5);
        AddStock(2, 10, quantity: 5);
        var order = AddOrder((10, 2));
        var service = CreateService();
        await service.Reserve(order);

        Assert.True((await service.Ship(order.Id, 2, [new ShipLine(order.OrderItems[0].Id, 2)], shipmentId: 5, userId: null)).Success);

        Assert.Equal(5, StockOf(1, 10).Quantity);
        Assert.Equal(0, StockOf(1, 10).ReservedQuantity);
        Assert.Equal(3, StockOf(2, 10).Quantity);
        Assert.Equal(8, _products[0].StockQuantity);
    }

    [Fact]
    public async Task Backflush_takes_out_unshipped_units_and_returns_come_back_at_their_cost()
    {
        AddWarehouse(1, priority: 1);
        AddProduct(10);
        AddStock(1, 10, quantity: 10, cost: 120);
        var order = AddOrder((10, 3));
        var service = CreateService();
        await service.Reserve(order);

        Assert.True((await service.Backflush(order.Id, null, "complete")).Success);
        Assert.Equal(7, StockOf(1, 10).Quantity);
        Assert.Equal(0, StockOf(1, 10).ReservedQuantity);

        // A shipment created afterwards does not take the units out twice.
        Assert.True((await service.Ship(order.Id, 1, [new ShipLine(order.OrderItems[0].Id, 3)], shipmentId: 9, userId: null)).Success);
        Assert.Equal(7, StockOf(1, 10).Quantity);

        // Cost changed since; the return comes back at the cost it left with.
        StockOf(1, 10).AverageCost = 200;
        Assert.True((await service.Return(order.OrderItems[0].Id, 5, null, returnRequestId: 1, "RR-1", null)).Success);
        Assert.Equal(10, StockOf(1, 10).Quantity);
        var back = _movements.Last();
        Assert.Equal(StockMovementType.CustomerReturn, back.Type);
        Assert.Equal(3, back.Quantity);
        Assert.Equal(120m, back.UnitCost);
    }

    [Fact]
    public async Task A_combo_reserves_and_ships_its_components()
    {
        AddWarehouse(1, priority: 1);
        AddProduct(10);
        AddProduct(11);
        AddProduct(20);
        _components.Add(new ProductComponent { ProductId = 20, ComponentId = 10, Quantity = 2 });
        _components.Add(new ProductComponent { ProductId = 20, ComponentId = 11, Quantity = 1 });
        AddStock(1, 10, quantity: 10);
        AddStock(1, 11, quantity: 10);
        var order = AddOrder((20, 3));
        var service = CreateService();

        Assert.True((await service.Reserve(order)).Success);
        Assert.Equal(6, StockOf(1, 10).ReservedQuantity);
        Assert.Equal(3, StockOf(1, 11).ReservedQuantity);
        Assert.Equal(2, _products.First(x => x.Id == 20).StockQuantity);

        Assert.True((await service.Ship(order.Id, 1, [new ShipLine(order.OrderItems[0].Id, 3)], shipmentId: 1, userId: null)).Success);
        Assert.Equal(4, StockOf(1, 10).Quantity);
        Assert.Equal(7, StockOf(1, 11).Quantity);
        Assert.All(_movements.Where(x => x.Type == StockMovementType.Sale), x => Assert.Equal(20, x.BundleProductId));
    }

    [Fact]
    public async Task An_order_with_a_set_warehouse_is_held_only_there_and_fails_when_that_one_is_short()
    {
        // A cash register sells from its own warehouse, even when a warehouse earlier in priority has the goods.
        AddWarehouse(1, priority: 1);
        AddWarehouse(2, priority: 2);
        AddProduct(10);
        AddStock(1, 10, quantity: 50);
        AddStock(2, 10, quantity: 1);
        var order = AddOrder((10, 2));
        order.StockWarehouseId = 2;

        var result = await CreateService().Reserve(order);

        Assert.False(result.Success);
        Assert.Contains("There are only 1 items available", result.Error);
        Assert.Equal(0, StockOf(1, 10).ReservedQuantity);
        Assert.Equal(0, StockOf(2, 10).ReservedQuantity);
    }

    [Fact]
    public async Task An_order_with_a_set_warehouse_is_held_and_backflushed_from_that_warehouse()
    {
        AddWarehouse(1, priority: 1);
        AddWarehouse(2, priority: 2);
        AddProduct(10);
        AddStock(1, 10, quantity: 50);
        AddStock(2, 10, quantity: 10);
        var order = AddOrder((10, 2));
        order.StockWarehouseId = 2;
        var service = CreateService();

        Assert.True((await service.Reserve(order)).Success);
        Assert.Equal(2, StockOf(2, 10).ReservedQuantity);
        Assert.Equal(0, StockOf(1, 10).ReservedQuantity);

        Assert.True((await service.Backflush(order.Id, null, "sold at the counter")).Success);
        Assert.Equal(8, StockOf(2, 10).Quantity);
        Assert.Equal(50, StockOf(1, 10).Quantity);
        Assert.All(_movements.Where(x => x.Type == StockMovementType.Sale), x => Assert.Equal(2, x.WarehouseId));
    }

    private void AddComboInTwoWarehouses()
    {
        AddWarehouse(1, priority: 1);
        AddWarehouse(2, priority: 2);
        AddProduct(10);
        AddProduct(11);
        AddProduct(20);
        _components.Add(new ProductComponent { ProductId = 20, ComponentId = 10, Quantity = 2 });
        _components.Add(new ProductComponent { ProductId = 20, ComponentId = 11, Quantity = 1 });
        AddStock(1, 10, quantity: 100);
        AddStock(1, 11, quantity: 100);
        AddStock(2, 10, quantity: 4);
        AddStock(2, 11, quantity: 1);
    }

    [Fact]
    public async Task A_combo_with_a_set_warehouse_takes_its_components_only_from_there()
    {
        AddComboInTwoWarehouses();
        var order = AddOrder((20, 1));
        order.StockWarehouseId = 2;

        Assert.True((await CreateService().Reserve(order)).Success);
        Assert.Equal(2, StockOf(2, 10).ReservedQuantity);
        Assert.Equal(1, StockOf(2, 11).ReservedQuantity);
        Assert.Equal(0, StockOf(1, 10).ReservedQuantity);
        Assert.Equal(0, StockOf(1, 11).ReservedQuantity);
    }

    [Fact]
    public async Task A_combo_with_a_set_warehouse_fails_when_a_component_is_short_there()
    {
        // Two combos need 2 × component 11; the set warehouse has one, the other warehouse plenty.
        AddComboInTwoWarehouses();
        var order = AddOrder((20, 2));
        order.StockWarehouseId = 2;

        Assert.False((await CreateService().Reserve(order)).Success);
        Assert.Equal(0, StockOf(1, 11).ReservedQuantity);
    }
}
