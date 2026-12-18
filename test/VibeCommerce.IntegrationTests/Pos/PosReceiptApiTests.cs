using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Pos.Models;
using VibeCommerce.Module.Pos.Services;
using Xunit;
using static VibeCommerce.IntegrationTests.Pos.PosTestHelpers;

namespace VibeCommerce.IntegrationTests.Pos;

/// <summary>"Dữ liệu hoá đơn" (spec <c>pos-sales</c>) over PostgreSQL.</summary>
[Collection(PosCollection.Name)]
public class PosReceiptApiTests(PosApiFactory factory)
{
    private sealed record Till(PosRegister Register, User Cashier, HttpClient Client);

    private async Task<Till> OpenTill()
    {
        var register = await Register(factory);
        var (_, cashier, client) = await Cashier(factory, register.Id);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("pos/v1/shifts", new { openingCash = 0 })).StatusCode);
        return new Till(register, cashier, client);
    }

    private Task<T> Db<T>(Func<VibeDbContext, IServiceProvider, Task<T>> action) =>
        factory.InScope(services => action(services.GetRequiredService<VibeDbContext>(), services));

    private Task SetSettings(params (string Key, string Value)[] values) =>
        factory.InScope(async services =>
        {
            var db = services.GetRequiredService<VibeDbContext>();
            foreach (var (key, value) in values)
            {
                (await db.Set<AppSetting>().SingleAsync(x => x.Id == key)).Value = value;
            }

            await db.SaveChangesAsync();
            ((IConfigurationRoot)services.GetRequiredService<IConfiguration>()).Reload();
        });

    private async Task<long> SellOne(Till till, decimal price, string method = "cash", long? customerId = null)
    {
        var product = await Db(async (db, services) =>
        {
            var p = await TestData.Product(db, price, trackStock: true);
            await TestData.Receive(services, till.Register.WarehouseId, p.Id, 5);
            return p;
        });
        var response = await till.Client.PostAsJsonAsync("pos/v1/sales", new
        {
            clientSaleId = Guid.NewGuid(),
            lines = new[] { new { productId = product.Id, quantity = 2 } },
            customerId,
            payment = new { method, tendered = method == "cash" ? 500_000 : (decimal?)null }
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await Json(response)).GetProperty("orderId").GetInt64();
    }

    private static Task<HttpResponseMessage> Receipt(HttpClient client, long orderId, bool reprint = false) =>
        client.GetAsync($"pos/v1/sales/{orderId}/receipt" + (reprint ? "?reprint=true" : ""));

    [Fact]
    public async Task The_shift_lists_its_sales_newest_first_with_their_print_count()
    {
        var till = await OpenTill();
        var first = await SellOne(till, 100_000);
        var second = await SellOne(till, 50_000);
        await Receipt(till.Client, first);

        var response = await till.Client.GetAsync("pos/v1/shifts/current/sales");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var sales = (await Json(response)).EnumerateArray().ToList();
        Assert.Equal([second, first], sales.Select(x => x.GetProperty("orderId").GetInt64()));
        Assert.Equal(0, sales[0].GetProperty("printCount").GetInt32());
        Assert.Equal(1, sales[1].GetProperty("printCount").GetInt32());
        Assert.Equal("PosCash", sales[0].GetProperty("paymentMethod").GetString());
        Assert.Equal(500_000m, sales[0].GetProperty("tendered").GetDecimal());
        Assert.True(sales[0].GetProperty("isWalkIn").GetBoolean());
        Assert.Equal(70, sales[0].GetProperty("status").GetInt32());

        // Another register's cashier has no open shift there: no list.
        var otherRegister = await Register(factory);
        var (_, _, other) = await Cashier(factory, otherRegister.Id);
        Assert.Equal("pos-shift-not-open", await Code(await other.GetAsync("pos/v1/shifts/current/sales")));
    }

    [Fact]
    public async Task The_receipt_has_the_sale_and_a_reprint_is_marked_and_counted()
    {
        await SetSettings(("Pos.ReceiptHeader", "CỬA HÀNG VIBE"), ("Pos.ReceiptFooter", "Cảm ơn quý khách"), ("Pos.ReceiptTaxCode", "0312345678"),
            ("Pos.ReceiptLogo", "logo-vibe.png"), ("Pos.ReceiptQrUrl", "https://vibe.vn/tra-cuu?don={orderId}"));
        var till = await OpenTill();
        var orderId = await SellOne(till, 180_000);

        var response = await Receipt(till.Client, orderId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var receipt = await Json(response);
        Assert.Equal(orderId, receipt.GetProperty("orderId").GetInt64());
        Assert.Equal("CỬA HÀNG VIBE", receipt.GetProperty("header").GetString());
        Assert.Equal("Cảm ơn quý khách", receipt.GetProperty("footer").GetString());
        Assert.Equal("0312345678", receipt.GetProperty("taxCode").GetString());
        Assert.Equal("1 Test", receipt.GetProperty("storeAddress").GetString().Split(',')[0]);
        Assert.Equal(till.Register.Code, receipt.GetProperty("registerCode").GetString());
        Assert.Equal(till.Cashier.FullName, receipt.GetProperty("cashierName").GetString());
        Assert.True(receipt.GetProperty("isWalkIn").GetBoolean());
        Assert.Equal(WalkInCustomer.FullName, receipt.GetProperty("customerName").GetString());
        var line = Assert.Single(receipt.GetProperty("lines").EnumerateArray());
        Assert.Equal(2, line.GetProperty("quantity").GetInt32());
        Assert.Equal(360_000, line.GetProperty("total").GetDecimal());
        Assert.Equal(360_000, receipt.GetProperty("total").GetDecimal());
        Assert.Equal("Tiền mặt", receipt.GetProperty("paymentMethodName").GetString());
        Assert.Equal(500_000, receipt.GetProperty("tendered").GetDecimal());
        Assert.Equal(140_000, receipt.GetProperty("change").GetDecimal());
        Assert.EndsWith("+07:00", receipt.GetProperty("soldOn").GetString());
        Assert.False(receipt.GetProperty("isReprint").GetBoolean());
        Assert.Equal(1, receipt.GetProperty("printCount").GetInt32());
        Assert.Equal("/user-content/logo-vibe.png", receipt.GetProperty("logoUrl").GetString());
        Assert.Equal($"https://vibe.vn/tra-cuu?don={orderId}", receipt.GetProperty("qrUrl").GetString());

        var again = await Json(await Receipt(till.Client, orderId, reprint: true));
        Assert.True(again.GetProperty("isReprint").GetBoolean());
        Assert.Equal(2, again.GetProperty("printCount").GetInt32());
        Assert.Equal(2, await Db((db, _) => TestData.Fresh<PosSale>(db).Where(x => x.OrderId == orderId).Select(x => x.PrintCount).SingleAsync()));
    }

    [Fact]
    public async Task Another_registers_order_is_not_found()
    {
        var q1 = await OpenTill();
        var q2 = await OpenTill();
        var orderId = await SellOne(q1, 50_000);

        var response = await Receipt(q2.Client, orderId);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0, await Db((db, _) => TestData.Fresh<PosSale>(db).Where(x => x.OrderId == orderId).Select(x => x.PrintCount).SingleAsync()));
    }

    [Fact]
    public async Task A_transfer_has_a_receipt_once_confirmed_with_its_reference_and_the_customer()
    {
        await SetSettings(("Pos.VietQrBankBin", "970436"), ("Pos.VietQrAccountNumber", "0123456789"));
        var till = await OpenTill();
        var customer = await Db((db, _) => TestData.Customer(db, "Nguyễn Văn B"));
        var orderId = await SellOne(till, 100_000, "vietqr", customer.Id);

        var pending = await Receipt(till.Client, orderId);
        Assert.Equal((HttpStatusCode)422, pending.StatusCode);
        Assert.Equal(PosErrors.OrderNotPaid, await Code(pending));

        Assert.Equal(HttpStatusCode.OK, (await till.Client.PostAsJsonAsync($"pos/v1/sales/{orderId}/confirm-transfer", new { reference = "FT2635012345" })).StatusCode);
        var receipt = await Json(await Receipt(till.Client, orderId));
        Assert.Equal("Chuyển khoản VietQR", receipt.GetProperty("paymentMethodName").GetString());
        Assert.Equal("FT2635012345", receipt.GetProperty("transferReference").GetString());
        Assert.Equal("Nguyễn Văn B", receipt.GetProperty("customerName").GetString());
        Assert.False(receipt.GetProperty("isWalkIn").GetBoolean());
        Assert.Equal(JsonValueKindNull, receipt.GetProperty("tendered").ValueKind);
    }

    private const System.Text.Json.JsonValueKind JsonValueKindNull = System.Text.Json.JsonValueKind.Null;
}
