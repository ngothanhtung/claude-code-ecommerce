using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Inventory.Services;
using Microsoft.Extensions.DependencyInjection;

namespace VibeCommerce.IntegrationTests;

/// <summary>Rows the tests need, with unique names so tests sharing a database never collide.</summary>
public static class TestData
{
    /// <summary>Seeded admin (staff) account.</summary>
    public const long AdminId = 10;

    /// <summary>Seeded address of the default warehouse (Vietnam, TP.HCM).</summary>
    public const long SeededAddressId = 1;

    public static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..(prefix.Length + 13)];

    public static async Task<User> Customer(VibeDbContext db, string fullName = "Khách thử")
    {
        var email = Unique("c") + "@test.local";
        var user = new User
        {
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            FullName = fullName,
            UserGuid = Guid.NewGuid(),
            SecurityStamp = Guid.NewGuid().ToString(),
            AccountType = AccountType.Customer,
            CreatedOn = DateTimeOffset.UtcNow,
            LatestUpdatedOn = DateTimeOffset.UtcNow
        };
        db.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    public static async Task<Product> Product(VibeDbContext db, decimal price, bool trackStock = false, string gtin = null, string sku = null)
    {
        var name = Unique("p");
        var product = new Product
        {
            Name = name,
            Slug = name,
            NormalizedName = name,
            Price = price,
            IsPublished = true,
            PublishedOn = DateTimeOffset.UtcNow,
            IsAllowToOrder = true,
            IsVisibleIndividually = true,
            StockTrackingIsEnabled = trackStock,
            Gtin = gtin,
            Sku = sku ?? name.ToUpperInvariant(),
            CreatedOn = DateTimeOffset.UtcNow,
            LatestUpdatedOn = DateTimeOffset.UtcNow,
            CreatedById = AdminId,
            LatestUpdatedById = AdminId
        };
        db.Add(product);
        await db.SaveChangesAsync();
        return product;
    }

    public static async Task<Warehouse> Warehouse(VibeDbContext db, int priority = 0)
    {
        var address = new Address { AddressLine1 = "1 Test", ContactName = "Kho", CountryId = "VN", StateOrProvinceId = 79 };
        var warehouse = new Warehouse { Name = Unique("w"), Code = Unique("W").ToUpperInvariant(), Priority = priority, IsActive = true, Address = address };
        db.Add(warehouse);
        await db.SaveChangesAsync();
        return warehouse;
    }

    /// <summary>Puts units into a warehouse through the inventory service (ledger row + caches, like a receipt).</summary>
    public static async Task Receive(IServiceProvider services, long warehouseId, long productId, int quantity)
    {
        var result = await services.GetRequiredService<IInventoryService>().Post(
        [
            new StockMove { WarehouseId = warehouseId, ProductId = productId, Type = StockMovementType.Receipt, Quantity = quantity, UnitCost = 1000, SourceType = StockSources.System }
        ]);
        Xunit.Assert.True(result.Success, result.Error);
    }

    /// <summary>A parent with variants and its variants (one per name).</summary>
    public static async Task<(Product Parent, Product[] Variants)> ProductWithVariants(VibeDbContext db, decimal price, bool trackStock, params string[] skus)
    {
        var parent = await Product(db, price, trackStock);
        parent.HasOptions = true;
        var variants = new Product[skus.Length];
        for (var i = 0; i < skus.Length; i++)
        {
            variants[i] = await Product(db, price, trackStock, sku: skus[i]);
            variants[i].IsVisibleIndividually = false;
            db.Add(new ProductLink { ProductId = parent.Id, LinkedProductId = variants[i].Id, LinkType = ProductLinkType.Super });
        }

        await db.SaveChangesAsync();
        return (parent, variants);
    }

    public static Task<Address> SeededAddress(VibeDbContext db) => db.Set<Address>().AsNoTracking().SingleAsync(x => x.Id == SeededAddressId);

    public static Task<T> Find<T>(VibeDbContext db, long id) where T : VibeCommerce.Infrastructure.Models.EntityBase =>
        db.Set<T>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);

    public static IQueryable<T> Fresh<T>(VibeDbContext db) where T : class => db.Set<T>().AsNoTracking();
}
