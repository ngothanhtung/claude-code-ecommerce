using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using VibeCommerce.Module.Inventory.Event;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Inventory.Services;
using Xunit;

namespace VibeCommerce.Module.Inventory.Tests;

public class InventoryServiceTests
{
    private readonly InventoryTestStore _store = new();

    public InventoryServiceTests()
    {
        _store.AddWarehouse(1, priority: 1);
        _store.AddWarehouse(2, priority: 2);
        _store.AddProduct(10);
    }

    private static StockMove Move(long warehouseId, long productId, StockMovementType type, int quantity, int reserved = 0, decimal? cost = null) => new()
    {
        WarehouseId = warehouseId,
        ProductId = productId,
        Type = type,
        Quantity = quantity,
        ReservedChange = reserved,
        UnitCost = cost,
        SourceType = StockSources.Document
    };

    [Fact]
    public async Task Receipts_keep_a_moving_average_cost_and_write_the_ledger()
    {
        var service = _store.CreateService();

        Assert.True((await service.Post([Move(1, 10, StockMovementType.Receipt, 10, cost: 100)])).Success);
        Assert.True((await service.Post([Move(1, 10, StockMovementType.Receipt, 10, cost: 200)])).Success);
        Assert.True((await service.Post([Move(1, 10, StockMovementType.Issue, -5)])).Success);

        var stock = _store.Stocks.Single();
        Assert.Equal(15, stock.Quantity);
        Assert.Equal(150m, stock.AverageCost);
        Assert.Equal(15, _store.Products.Single().StockQuantity);

        Assert.Equal(3, _store.Movements.Count);
        var issue = _store.Movements.Last();
        Assert.Equal(-5, issue.Quantity);
        Assert.Equal(150m, issue.UnitCost);
        Assert.Equal(-750m, issue.Value);
        Assert.Equal(15, issue.QuantityAfter);
        // Ledger adds up to the stock.
        Assert.Equal(stock.Quantity, _store.Movements.Sum(x => x.Quantity));
    }

    [Fact]
    public async Task Units_held_for_orders_cannot_be_issued_and_a_failed_batch_is_discarded()
    {
        _store.AddStock(1, 10, quantity: 10, reserved: 8);
        var service = _store.CreateService();

        var result = await service.Post([Move(1, 10, StockMovementType.Issue, -3)]);

        Assert.False(result.Success);
        Assert.Contains("chỉ còn 2", result.Error);
        Assert.Equal(0, _store.Saves);
        Assert.NotEmpty(_store.Discarded);
    }

    [Fact]
    public async Task On_hand_never_goes_negative()
    {
        _store.AddStock(1, 10, quantity: 2);
        var service = _store.CreateService();

        var result = await service.Post([new StockMove { WarehouseId = 1, ProductId = 10, Type = StockMovementType.CountAdjustment, Quantity = -3, AllowBelowReserved = true }]);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Reservations_lower_the_sellable_quantity_and_a_sale_uses_them()
    {
        _store.AddStock(1, 10, quantity: 10, cost: 50);
        _store.AddStock(2, 10, quantity: 4, cost: 50);
        var service = _store.CreateService();

        Assert.True((await service.Post([Move(1, 10, StockMovementType.Reserve, 0, reserved: 6)])).Success);
        Assert.Equal(8, _store.Products.Single().StockQuantity);

        Assert.True((await service.Post([Move(1, 10, StockMovementType.Sale, -6, reserved: -6)])).Success);
        var stock = _store.Stocks.First(x => x.WarehouseId == 1);
        Assert.Equal(4, stock.Quantity);
        Assert.Equal(0, stock.ReservedQuantity);
        Assert.Equal(8, _store.Products.Single().StockQuantity);
        Assert.Equal(-300m, _store.Movements.Last().Value);
    }

    [Fact]
    public async Task Inactive_warehouses_do_not_count_as_sellable()
    {
        _store.Warehouses.First(x => x.Id == 2).IsActive = false;
        _store.AddStock(1, 10, quantity: 3);
        _store.AddStock(2, 10, quantity: 50);
        var service = _store.CreateService();

        await service.Refresh([10]);

        Assert.Equal(3, _store.Products.Single().StockQuantity);
    }

    [Fact]
    public async Task A_combo_can_be_sold_as_often_as_its_scarcest_component_allows()
    {
        _store.AddProduct(11);
        var kit = _store.AddProduct(20);
        _store.Components.Add(new ProductComponent { ProductId = 20, ComponentId = 10, Quantity = 2 });
        _store.Components.Add(new ProductComponent { ProductId = 20, ComponentId = 11, Quantity = 1 });
        _store.AddStock(1, 10, quantity: 9);
        _store.AddStock(1, 11, quantity: 7);
        var service = _store.CreateService();

        await service.Refresh([10, 11]);
        Assert.Equal(4, kit.StockQuantity);

        await service.Post([Move(1, 11, StockMovementType.Issue, -5)]);
        Assert.Equal(2, kit.StockQuantity);
    }

    [Fact]
    public async Task Reversing_a_receipt_takes_the_units_out_at_their_cost()
    {
        var service = _store.CreateService();
        await service.Post([Move(1, 10, StockMovementType.Receipt, 10, cost: 100)]);
        await service.Post([Move(1, 10, StockMovementType.Receipt, 10, cost: 300)]);

        var result = await service.Post([new StockMove { WarehouseId = 1, ProductId = 10, Type = StockMovementType.Receipt, Quantity = -10, UnitCost = 300, IsReversal = true }]);

        Assert.True(result.Success);
        var stock = _store.Stocks.Single();
        Assert.Equal(10, stock.Quantity);
        Assert.Equal(100m, stock.AverageCost);
        Assert.Equal(-3000m, _store.Movements.Last().Value);
    }

    [Fact]
    public async Task Back_in_stock_is_published_when_the_sellable_quantity_comes_back()
    {
        _store.AddStock(1, 10, quantity: 0);
        var service = _store.CreateService();

        await service.Post([Move(1, 10, StockMovementType.Receipt, 5, cost: 10)]);

        _store.Events.Verify(x => x.Publish(It.Is<ProductBackInStock>(e => e.ProductId == 10), It.IsAny<CancellationToken>()), Times.Once);
    }
}
