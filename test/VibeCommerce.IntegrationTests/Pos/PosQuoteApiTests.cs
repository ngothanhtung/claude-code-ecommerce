using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Checkouts.Models;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Pos.Models;
using VibeCommerce.Module.Pos.Services;
using VibeCommerce.Module.Pricing.Models;
using Xunit;
using static VibeCommerce.IntegrationTests.Pos.PosTestHelpers;

namespace VibeCommerce.IntegrationTests.Pos;

/// <summary>"Server tính tiền đơn tại quầy" (spec <c>pos-sales</c>) over PostgreSQL.</summary>
[Collection(PosCollection.Name)]
public class PosQuoteApiTests(PosApiFactory factory)
{
    private async Task<(PosRegister Register, HttpClient Client)> Setup()
    {
        var register = await Register(factory);
        var (_, _, client) = await Cashier(factory, register.Id);
        return (register, client);
    }

    private Task<T> Db<T>(Func<VibeDbContext, IServiceProvider, Task<T>> action) =>
        factory.InScope(services => action(services.GetRequiredService<VibeDbContext>(), services));

    private static Task<HttpResponseMessage> Quote(HttpClient client, object body) => client.PostAsJsonAsync("pos/v1/sales/quote", body);

    [Fact]
    public async Task An_automatic_category_discount_is_applied_with_its_name()
    {
        var (_, client) = await Setup();
        var ruleName = TestData.Unique("Giảm áo");
        var shirt = await Db(async (db, _) =>
        {
            var product = await TestData.Product(db, 200_000);
            var category = new Category { Name = TestData.Unique("Áo"), Slug = TestData.Unique("ao"), IsPublished = true };
            db.Add(category);
            db.Add(new ProductCategory { Category = category, ProductId = product.Id });
            var rule = new CartRule
            {
                Name = ruleName,
                IsActive = true,
                StartOn = DateTimeOffset.UtcNow.AddDays(-1),
                DiscountType = DiscountType.AssignedToCategories,
                UsePercentage = true,
                DiscountPercentage = 10
            };
            rule.Categories.Add(new CartRuleCategory { Category = category, CartRule = rule });
            db.Add(rule);
            await db.SaveChangesAsync();
            return product;
        });

        var response = await Quote(client, new { lines = new[] { new { productId = shirt.Id, quantity = 2 } } });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var quote = await Json(response);
        Assert.Equal(400_000, quote.GetProperty("subTotal").GetDecimal());
        Assert.Equal(40_000, quote.GetProperty("discount").GetDecimal());
        Assert.Contains(ruleName, quote.GetProperty("discountNames").GetString());
        Assert.Equal(360_000, quote.GetProperty("total").GetDecimal());
        Assert.True(quote.GetProperty("isWalkIn").GetBoolean());
        Assert.True(quote.GetProperty("canPay").GetBoolean());
        var line = quote.GetProperty("lines")[0];
        Assert.Equal(200_000, line.GetProperty("unitPrice").GetDecimal());
        Assert.Equal(2, line.GetProperty("quantity").GetInt32());
    }

    [Fact]
    public async Task An_expired_coupon_is_reported_and_left_out_of_the_totals()
    {
        var (_, client) = await Setup();
        var code = TestData.Unique("HET").ToUpperInvariant();
        var product = await Db(async (db, _) =>
        {
            var p = await TestData.Product(db, 100_000);
            var rule = new CartRule
            {
                Name = TestData.Unique("Mã hết hạn"),
                IsActive = true,
                IsCouponRequired = true,
                StartOn = DateTimeOffset.UtcNow.AddDays(-30),
                EndOn = DateTimeOffset.UtcNow.AddDays(-1),
                DiscountType = DiscountType.AssignedToOrderTotal,
                UsePercentage = false,
                DiscountAmount = 50_000
            };
            rule.Coupons.Add(new Coupon { Code = code, CartRule = rule });
            db.Add(rule);
            await db.SaveChangesAsync();
            return p;
        });

        var quote = await Json(await Quote(client, new { lines = new[] { new { productId = product.Id, quantity = 1 } }, couponCode = code }));

        Assert.Equal(0, quote.GetProperty("discount").GetDecimal());
        Assert.Equal(100_000, quote.GetProperty("total").GetDecimal());
        Assert.False(string.IsNullOrEmpty(quote.GetProperty("couponError").GetString()));
        Assert.True(quote.GetProperty("canPay").GetBoolean());
    }

    [Fact]
    public async Task A_line_short_at_the_registers_warehouse_cannot_be_paid_even_with_stock_online()
    {
        var (register, client) = await Setup();
        var product = await Db(async (db, services) =>
        {
            var p = await TestData.Product(db, 50_000, trackStock: true);
            var online = await TestData.Warehouse(db);
            await TestData.Receive(services, register.WarehouseId, p.Id, 1);
            await TestData.Receive(services, online.Id, p.Id, 50);
            return p;
        });

        var quote = await Json(await Quote(client, new { lines = new[] { new { productId = product.Id, quantity = 2 } } }));

        var line = quote.GetProperty("lines")[0];
        Assert.True(line.GetProperty("short").GetBoolean());
        Assert.Equal(1, line.GetProperty("available").GetInt32());
        Assert.False(quote.GetProperty("canPay").GetBoolean());
    }

    [Fact]
    public async Task A_quote_saves_nothing()
    {
        var (_, client) = await Setup();
        var product = await Db((db, _) => TestData.Product(db, 10_000));
        async Task<(int, int)> Count() => await Db(async (db, _) =>
            (await db.Set<Checkout>().CountAsync(), await db.Set<CheckoutItem>().CountAsync()));
        var before = await Count();

        var response = await Quote(client, new { lines = new[] { new { productId = product.Id, quantity = 3 }, new { productId = product.Id, quantity = 1 } } });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(4, (await Json(response)).GetProperty("lines")[0].GetProperty("quantity").GetInt32());
        Assert.Equal(before, await Count());
    }

    [Fact]
    public async Task A_product_no_longer_sellable_is_flagged_and_bad_carts_are_refused()
    {
        var (_, client) = await Setup();
        var (sellable, hidden) = await Db(async (db, _) =>
        {
            var a = await TestData.Product(db, 10_000);
            var b = await TestData.Product(db, 20_000);
            b.IsPublished = false;
            await db.SaveChangesAsync();
            return (a, b);
        });

        var quote = await Json(await Quote(client, new { lines = new[] { new { productId = sellable.Id, quantity = 1 }, new { productId = hidden.Id, quantity = 1 } } }));
        var lines = quote.GetProperty("lines").EnumerateArray().ToDictionary(x => x.GetProperty("productId").GetInt64());
        Assert.True(lines[sellable.Id].GetProperty("sellable").GetBoolean());
        Assert.False(lines[hidden.Id].GetProperty("sellable").GetBoolean());
        Assert.Equal(10_000, quote.GetProperty("total").GetDecimal());
        Assert.False(quote.GetProperty("canPay").GetBoolean());

        Assert.Equal(PosErrors.CartEmpty, await Code(await Quote(client, new { lines = Array.Empty<object>() })));
        Assert.Equal(PosErrors.QuantityInvalid, await Code(await Quote(client, new { lines = new[] { new { productId = sellable.Id, quantity = 0 } } })));
        Assert.Equal(PosErrors.CustomerNotFound,
            await Code(await Quote(client, new { lines = new[] { new { productId = sellable.Id, quantity = 1 } }, customerId = TestData.AdminId })));
    }
}
