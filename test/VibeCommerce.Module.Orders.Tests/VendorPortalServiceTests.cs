using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MockQueryable.Moq;
using Moq;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Shipments.Models;
using VibeCommerce.Module.Shipments.Services;
using VibeCommerce.Module.Vendors.FrontStore.Services;
using Xunit;

namespace VibeCommerce.Module.Orders.Tests;

/// <summary>The seller portal only ever shows the signed-in seller's own orders, products, stock and shipments.</summary>
public class VendorPortalServiceTests
{
    private const long VendorA = 1;
    private const long VendorB = 2;
    private const long ClosedVendor = 3;
    private const long SellerA = 31;
    private const long SellerB = 32;

    private readonly List<User> _users = [];
    private readonly List<Vendor> _vendors = [];
    private readonly List<Order> _orders = [];
    private readonly List<Product> _products = [];
    private readonly List<Warehouse> _warehouses = [];
    private readonly List<Stock> _stocks = [];
    private readonly List<Shipment> _shipments = [];
    private long _nextId = 1000;

    public VendorPortalServiceTests()
    {
        _vendors.Add(Vendor(VendorA, active: true));
        _vendors.Add(Vendor(VendorB, active: true));
        _vendors.Add(Vendor(ClosedVendor, active: false));
        _users.Add(new User { Id = SellerA, AccountType = AccountType.Vendor, VendorId = VendorA, FullName = "Bán A", Email = "a@example.test" });
        _users.Add(new User { Id = SellerB, AccountType = AccountType.Vendor, VendorId = VendorB, FullName = "Bán B", Email = "b@example.test" });

        foreach (var vendorId in new long?[] { VendorA, VendorB, null })
        {
            var warehouse = Entity(new Warehouse { Name = $"Kho {vendorId?.ToString() ?? "shop"}", VendorId = vendorId, IsActive = true });
            _warehouses.Add(warehouse);
            var product = Entity(new Product { Name = $"SP {vendorId?.ToString() ?? "shop"}", VendorId = vendorId, IsVisibleIndividually = true });
            _products.Add(product);
            _stocks.Add(Entity(new Stock { Product = product, ProductId = product.Id, Warehouse = warehouse, WarehouseId = warehouse.Id, Quantity = 5 }));
            var order = Entity(new Order
            {
                VendorId = vendorId,
                CreatedOn = DateTimeOffset.UtcNow.AddDays(-1),
                OrderStatus = OrderStatus.New,
                OrderTotal = 100,
                ShippingAddress = new OrderAddress { ContactName = "Khách" }
            });
            order.OrderItems.Add(new OrderItem { Order = order, Product = product, ProductId = product.Id, Quantity = 1 });
            _orders.Add(order);
            _shipments.Add(Entity(new Shipment
            {
                Order = order,
                OrderId = order.Id,
                VendorId = vendorId,
                Warehouse = warehouse,
                WarehouseId = warehouse.Id,
                CarrierId = ShippingCarriers.Manual,
                CreatedOn = DateTimeOffset.UtcNow
            }));
        }

        // A deleted product and a product moved to another seller while its stock stayed in the old seller's warehouse.
        _products.Add(Entity(new Product { Name = "Đã xoá", VendorId = VendorA, IsDeleted = true, IsVisibleIndividually = true }));
        var moved = Entity(new Product { Name = "Đã chuyển", VendorId = VendorB, IsVisibleIndividually = true });
        _products.Add(moved);
        var warehouseA = _warehouses.First(x => x.VendorId == VendorA);
        _stocks.Add(Entity(new Stock { Product = moved, ProductId = moved.Id, Warehouse = warehouseA, WarehouseId = warehouseA.Id, Quantity = 2 }));
    }

    private T Entity<T>(T entity) where T : EntityBase
    {
        typeof(EntityBaseWithTypedId<long>).GetProperty(nameof(EntityBase.Id))!.SetValue(entity, _nextId++);
        return entity;
    }

    private static Vendor Vendor(long id, bool active)
    {
        var vendor = new Vendor { Name = "Vendor " + id, Slug = "v" + id, IsActive = active };
        typeof(EntityBaseWithTypedId<long>).GetProperty(nameof(EntityBase.Id))!.SetValue(vendor, id);
        return vendor;
    }

    private static IRepository<T> Repository<T>(List<T> list) where T : class, IEntityWithTypedId<long>
    {
        var repository = new Mock<IRepository<T>>();
        repository.Setup(r => r.Query()).Returns(() => list.ToList().BuildMock());
        return repository.Object;
    }

    private VendorPortalService CreateService() =>
        new(Repository(_users), Repository(_vendors), Repository(_orders), Repository(_products), Repository(_stocks), Repository(_warehouses),
            Repository(_shipments), new ShippingCarrierRegistry([new ManualCarrier()]), Mock.Of<IMediaService>());

    [Fact]
    public async Task A_seller_sees_only_its_own_data()
    {
        var service = CreateService();
        var query = new VendorListQuery();

        var orders = (await service.GetOrders(SellerA, query)).Value;
        var products = (await service.GetProducts(SellerA, query)).Value;
        var stock = (await service.GetStock(SellerA, query)).Value;
        var shipments = (await service.GetShipments(SellerA, query)).Value;
        var warehouses = (await service.GetWarehouses(SellerA)).Value;

        Assert.All(orders.Items, o => Assert.Equal(VendorA, _orders.Single(x => x.Id == o.Id).VendorId));
        Assert.Single(orders.Items);
        Assert.Equal("SP 1", Assert.Single(products.Items).Name);
        Assert.Equal("SP 1", Assert.Single(stock.Items).ProductName);
        Assert.Equal(_orders.Single(x => x.VendorId == VendorA).Id, Assert.Single(shipments.Items).OrderId);
        Assert.Equal("Kho 1", Assert.Single(warehouses).Name);

        var dashboard = (await service.GetDashboard(SellerA)).Value;
        Assert.Equal(1, dashboard.Products);
        Assert.Equal(1, dashboard.OpenOrders);
        Assert.Equal(1, dashboard.OpenShipments);
    }

    [Fact]
    public async Task Another_sellers_order_is_not_found()
    {
        var otherOrder = _orders.Single(x => x.VendorId == VendorB);
        var storeOrder = _orders.Single(x => x.VendorId == null);
        var service = CreateService();

        Assert.Equal(ResultErrors.NotFound, (await service.GetOrder(SellerA, otherOrder.Id)).Error);
        Assert.Equal(ResultErrors.NotFound, (await service.GetOrder(SellerA, storeOrder.Id)).Error);
        Assert.Equal(0, (await service.GetShipments(SellerA, new VendorListQuery { Search = otherOrder.Id.ToString() })).Value.Total);
    }

    [Fact]
    public async Task Only_active_users_of_an_active_seller_get_in()
    {
        _users.Add(new User { Id = 40, AccountType = AccountType.Customer, VendorId = VendorA });
        _users.Add(new User { Id = 41, AccountType = AccountType.Shipper, VendorId = VendorA });
        _users.Add(new User { Id = 42, AccountType = AccountType.Staff, VendorId = VendorA });
        _users.Add(new User { Id = 43, AccountType = AccountType.Vendor, VendorId = VendorA, IsActive = false });
        _users.Add(new User { Id = 44, AccountType = AccountType.Vendor, VendorId = VendorA, IsDeleted = true });
        _users.Add(new User { Id = 45, AccountType = AccountType.Vendor, VendorId = ClosedVendor });
        _users.Add(new User { Id = 46, AccountType = AccountType.Vendor, VendorId = null });
        var service = CreateService();

        foreach (var userId in new long[] { 40, 41, 42, 43, 44, 45, 46, 999 })
        {
            Assert.Equal(VendorPortalErrors.NotVendor, (await service.GetProfile(userId)).Error);
            Assert.Equal(VendorPortalErrors.NotVendor, (await service.GetOrders(userId, new VendorListQuery())).Error);
        }
    }

    [Fact]
    public async Task Pages_are_capped()
    {
        var page = (await CreateService().GetOrders(SellerA, new VendorListQuery { Page = -3, PageSize = 100_000 })).Value;
        Assert.Equal(1, page.Page);
        Assert.Equal(VendorPortalService.MaxPageSize, page.PageSize);
    }
}
