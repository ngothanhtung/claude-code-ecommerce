using System;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Pos.Models;
using VibeCommerce.Module.Pos.Services;
using Xunit;
using static VibeCommerce.IntegrationTests.Pos.PosTestHelpers;

namespace VibeCommerce.IntegrationTests.Pos;

/// <summary>Product lookup and catalog sync of the POS API over PostgreSQL.</summary>
[Collection(PosCollection.Name)]
public class PosCatalogApiTests(PosApiFactory factory)
{
    private async Task<(PosRegister Register, System.Net.Http.HttpClient Client)> Setup()
    {
        var register = await Register(factory);
        var (_, _, client) = await Cashier(factory, register.Id);
        return (register, client);
    }

    private Task<T> Db<T>(Func<VibeDbContext, IServiceProvider, Task<T>> action) =>
        factory.InScope(services => action(services.GetRequiredService<VibeDbContext>(), services));

    [Fact]
    public async Task Lookup_by_GTIN_returns_the_stock_of_the_registers_warehouse_only()
    {
        var (register, client) = await Setup();
        var gtin = "89" + Random.Shared.NextInt64(10_000_000_000, 99_999_999_999);
        var product = await Db(async (db, services) =>
        {
            var p = await TestData.Product(db, 120_000, trackStock: true, gtin: gtin);
            var online = await TestData.Warehouse(db);
            await TestData.Receive(services, register.WarehouseId, p.Id, 10);
            await TestData.Receive(services, online.Id, p.Id, 50);
            return p;
        });

        var response = await client.GetAsync($"pos/v1/products/lookup?code={gtin}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var item = (await Json(response)).GetProperty("item");
        Assert.Equal(product.Id, item.GetProperty("id").GetInt64());
        Assert.Equal(120_000, item.GetProperty("currentPrice").GetDecimal());
        Assert.Equal(10, item.GetProperty("available").GetInt32());
    }

    [Fact]
    public async Task Lookup_by_lower_case_SKU_and_by_the_parent_code_of_variants()
    {
        var (_, client) = await Setup();
        var sku = TestData.Unique("AO").ToUpperInvariant();
        var (parent, variants) = await Db((db, _) => TestData.ProductWithVariants(db, 200_000, false, sku + "-S", sku + "-M"));

        var bySku = await Json(await client.GetAsync($"pos/v1/products/lookup?code={sku.ToLowerInvariant()}-m"));
        Assert.Equal(variants[1].Id, bySku.GetProperty("item").GetProperty("id").GetInt64());
        Assert.Equal(parent.Id, bySku.GetProperty("item").GetProperty("parentId").GetInt64());
        Assert.Equal(JsonValueKind.Null, bySku.GetProperty("item").GetProperty("available").ValueKind);

        var byParent = await Json(await client.GetAsync($"pos/v1/products/lookup?code={parent.Sku}"));
        Assert.Equal(JsonValueKind.Null, byParent.GetProperty("item").ValueKind);
        Assert.Equal(variants.Select(x => x.Id), byParent.GetProperty("variants").EnumerateArray().Select(x => x.GetProperty("id").GetInt64()));

        var missing = await client.GetAsync("pos/v1/products/lookup?code=KHONG-CO-MA-NAY");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(PosErrors.ProductNotFound, await Code(missing));
    }

    [Fact]
    public async Task Syncing_since_the_last_download_returns_changed_and_removed_products()
    {
        var (register, client) = await Setup();
        var (repriced, hidden, restocked) = await Db(async (db, _) =>
            (await TestData.Product(db, 100_000), await TestData.Product(db, 100_000), await TestData.Product(db, 100_000, trackStock: true)));

        // First download: page through the whole catalog until our products are in.
        var since = await FullDownload(client, repriced.Id, hidden.Id, restocked.Id);

        await Db(async (db, services) =>
        {
            var a = await db.Set<Product>().SingleAsync(x => x.Id == repriced.Id);
            a.Price = 150_000;
            a.LatestUpdatedOn = DateTimeOffset.UtcNow;
            var b = await db.Set<Product>().SingleAsync(x => x.Id == hidden.Id);
            b.IsPublished = false;
            b.LatestUpdatedOn = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync();
            await TestData.Receive(services, register.WarehouseId, restocked.Id, 6);
            return 0;
        });

        var delta = await Json(await client.GetAsync($"pos/v1/catalog?since={Uri.EscapeDataString(since)}"));
        var products = delta.GetProperty("products").EnumerateArray().ToDictionary(x => x.GetProperty("id").GetInt64());
        Assert.Equal(150_000, products[repriced.Id].GetProperty("currentPrice").GetDecimal());
        Assert.Equal(6, products[restocked.Id].GetProperty("available").GetInt32());
        Assert.False(products.ContainsKey(hidden.Id));
        Assert.Contains(hidden.Id, delta.GetProperty("removedIds").EnumerateArray().Select(x => x.GetInt64()));
    }

    /// <summary>Downloads every page; returns the serverTime of the first page once all expected ids were seen.</summary>
    private static async Task<string> FullDownload(System.Net.Http.HttpClient client, params long[] expected)
    {
        string serverTime = null;
        var seen = new System.Collections.Generic.HashSet<long>();
        long? afterId = 0;
        while (afterId != null)
        {
            var page = await Json(await client.GetAsync($"pos/v1/catalog?afterId={afterId}"));
            serverTime ??= page.GetProperty("serverTime").GetString();
            foreach (var product in page.GetProperty("products").EnumerateArray())
            {
                seen.Add(product.GetProperty("id").GetInt64());
            }

            afterId = page.GetProperty("nextAfterId").ValueKind == JsonValueKind.Null ? null : page.GetProperty("nextAfterId").GetInt64();
        }

        Assert.All(expected, id => Assert.Contains(id, seen));
        return serverTime;
    }
}
