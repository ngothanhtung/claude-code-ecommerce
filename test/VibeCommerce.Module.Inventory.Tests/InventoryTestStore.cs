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

namespace VibeCommerce.Module.Inventory.Tests;

/// <summary>In-memory lists behind mocked repositories, and an inventory service on top of them.</summary>
public class InventoryTestStore
{
    public List<Stock> Stocks { get; } = [];

    public List<Product> Products { get; } = [];

    public List<Warehouse> Warehouses { get; } = [];

    public List<StockMovement> Movements { get; } = [];

    public List<ProductComponent> Components { get; } = [];

    public Mock<IDomainEventPublisher> Events { get; } = new();

    public int Saves { get; private set; }

    public List<object> Discarded { get; } = [];

    private long _nextId = 1000;

    public static void SetId(EntityBaseWithTypedId<long> entity, long id) =>
        typeof(EntityBaseWithTypedId<long>).GetProperty(nameof(EntityBase.Id))!.SetValue(entity, id);

    public Mock<IRepository<T>> Repository<T>(List<T> list) where T : EntityBase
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
        repository.Setup(r => r.Remove(It.IsAny<T>())).Callback<T>(x => list.Remove(x));
        repository.Setup(r => r.SaveChangesAsync()).Returns(() =>
        {
            Saves++;
            return Task.CompletedTask;
        });
        repository.Setup(r => r.BeginTransaction()).Returns(new Mock<IDbContextTransaction>().Object);
        return repository;
    }

    public IInventoryService CreateService()
    {
        var store = new Mock<IInventoryStore>();
        var transaction = new Mock<IInventoryTransaction>();
        store.Setup(x => x.BeginTransaction()).ReturnsAsync(transaction.Object);
        store.Setup(x => x.LockProducts(It.IsAny<IReadOnlyCollection<long>>())).Returns(Task.CompletedTask);
        store.Setup(x => x.Discard(It.IsAny<IEnumerable<object>>())).Callback<IEnumerable<object>>(Discarded.AddRange);
        return new InventoryService(Repository(Stocks).Object, Repository(Products).Object, Repository(Warehouses).Object,
            Repository(Movements).Object, Repository(Components).Object, store.Object, Events.Object);
    }

    public Warehouse AddWarehouse(long id, int priority = 0, bool active = true, long? vendorId = null)
    {
        var warehouse = new Warehouse(id) { Name = $"W{id}", Priority = priority, IsActive = active, VendorId = vendorId };
        Warehouses.Add(warehouse);
        return warehouse;
    }

    public Product AddProduct(long id, bool tracked = true)
    {
        var product = new Product { Name = $"P{id}", StockTrackingIsEnabled = tracked, IsAllowToOrder = true, IsPublished = true };
        SetId(product, id);
        Products.Add(product);
        return product;
    }

    public Stock AddStock(long warehouseId, long productId, int quantity, int reserved = 0, decimal cost = 0)
    {
        var stock = new Stock
        {
            WarehouseId = warehouseId,
            ProductId = productId,
            Quantity = quantity,
            ReservedQuantity = reserved,
            AverageCost = cost,
            Warehouse = Warehouses.First(x => x.Id == warehouseId),
            Product = Products.First(x => x.Id == productId)
        };
        SetId(stock, _nextId++);
        Stocks.Add(stock);
        return stock;
    }
}
