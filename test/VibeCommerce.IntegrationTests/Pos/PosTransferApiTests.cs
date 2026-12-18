using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Payments.Models;
using VibeCommerce.Module.Pos.Services;
using Xunit;
using static VibeCommerce.IntegrationTests.Pos.PosTestHelpers;

namespace VibeCommerce.IntegrationTests.Pos;

/// <summary>VietQR transfers (spec <c>pos-payments</c>) over PostgreSQL.</summary>
[Collection(PosCollection.Name)]
public class PosTransferApiTests(PosApiFactory factory)
{
    private const string Bin = "970436";
    private const string Account = "0123456789";

    private sealed record Till(long RegisterId, long WarehouseId, HttpClient Client);

    private async Task<Till> OpenTill()
    {
        var register = await Register(factory);
        var (_, _, client) = await Cashier(factory, register.Id);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("pos/v1/shifts", new { openingCash = 0 })).StatusCode);
        return new Till(register.Id, register.WarehouseId, client);
    }

    private Task<T> Db<T>(Func<VibeDbContext, IServiceProvider, Task<T>> action) =>
        factory.InScope(services => action(services.GetRequiredService<VibeDbContext>(), services));

    /// <summary>Saves the receiving account and reloads the host's settings (what the settings notification does).</summary>
    private Task SetVietQr(string bin, string account, string prefix = "VIBE") =>
        factory.InScope(async services =>
        {
            var db = services.GetRequiredService<VibeDbContext>();
            foreach (var (key, value) in new[]
            {
                ("Pos.VietQrBankBin", bin ?? ""),
                ("Pos.VietQrAccountNumber", account ?? ""),
                ("Pos.VietQrAccountName", "CUA HANG VIBE"),
                ("Pos.VietQrContentPrefix", prefix)
            })
            {
                (await db.Set<AppSetting>().SingleAsync(x => x.Id == key)).Value = value;
            }

            await db.SaveChangesAsync();
            ((IConfigurationRoot)services.GetRequiredService<IConfiguration>()).Reload();
        });

    private Task<Product> StockedProduct(long warehouseId, int quantity, decimal price) =>
        Db(async (db, services) =>
        {
            var product = await TestData.Product(db, price, trackStock: true);
            await TestData.Receive(services, warehouseId, product.Id, quantity);
            return product;
        });

    private static Task<HttpResponseMessage> Sell(HttpClient client, long productId, int quantity, string method = "vietqr", Guid? id = null, decimal? tendered = null) =>
        client.PostAsJsonAsync("pos/v1/sales", new
        {
            clientSaleId = id ?? Guid.NewGuid(),
            lines = new[] { new { productId, quantity } },
            payment = new { method, tendered }
        });

    private static Task<HttpResponseMessage> Confirm(HttpClient client, long orderId, string reference = null) =>
        client.PostAsJsonAsync($"pos/v1/sales/{orderId}/confirm-transfer", new { reference });

    private static Task<HttpResponseMessage> Cancel(HttpClient client, long orderId) =>
        client.PostAsync($"pos/v1/sales/{orderId}/cancel-transfer", null);

    private Task<Stock> StockOf(long warehouseId, long productId) =>
        Db((db, _) => TestData.Fresh<Stock>(db).SingleAsync(x => x.WarehouseId == warehouseId && x.ProductId == productId));

    private Task<Order> OrderOf(long id) => Db((db, _) => TestData.Fresh<Order>(db).SingleAsync(x => x.Id == id));

    private Task<Payment[]> PaymentsOf(long orderId) => Db((db, _) => TestData.Fresh<Payment>(db).Where(x => x.OrderId == orderId).ToArrayAsync());

    [Fact]
    public async Task VietQr_is_offered_only_once_the_receiving_account_is_set()
    {
        var till = await OpenTill();
        var product = await StockedProduct(till.WarehouseId, 5, 100_000);
        await SetVietQr(null, null);

        var methods = await Json(await till.Client.GetAsync("pos/v1/sales/payment-methods"));
        Assert.Equal(["cash"], methods.EnumerateArray().Select(x => x.GetProperty("method").GetString()));
        Assert.Equal(PosErrors.PaymentMethodInvalid, await Code(await Sell(till.Client, product.Id, 1)));

        await SetVietQr(Bin, Account);
        methods = await Json(await till.Client.GetAsync("pos/v1/sales/payment-methods"));
        Assert.Equal(["cash", "vietqr"], methods.EnumerateArray().Select(x => x.GetProperty("method").GetString()));
        Assert.Equal(Account, methods[1].GetProperty("accountNumber").GetString());
        Assert.Equal("Vietcombank", methods[1].GetProperty("bankName").GetString());
    }

    [Fact]
    public async Task A_transfer_sale_waits_for_payment_holds_the_stock_and_returns_the_qr_payload()
    {
        await SetVietQr(Bin, Account);
        var till = await OpenTill();
        var product = await StockedProduct(till.WarehouseId, 10, 180_000);
        var id = Guid.NewGuid();

        var response = await Sell(till.Client, product.Id, 2, id: id);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var sale = await Json(response);
        var orderId = sale.GetProperty("orderId").GetInt64();
        Assert.Equal((int)OrderStatus.PendingPayment, sale.GetProperty("status").GetInt32());
        var qr = sale.GetProperty("vietQr");
        var content = $"VIBE {orderId}";
        Assert.Equal(content, qr.GetProperty("content").GetString());
        Assert.Equal(360_000, qr.GetProperty("amount").GetDecimal());
        var payload = qr.GetProperty("payload").GetString();
        Assert.Equal(VietQrPayload.Build(Bin, Account, 360_000, content), payload);
        Assert.Contains("5406360000", payload);
        Assert.Contains($"62{4 + content.Length:00}08{content.Length:00}{content}", payload);

        var stock = await StockOf(till.WarehouseId, product.Id);
        Assert.Equal(10, stock.Quantity);
        Assert.Equal(2, stock.ReservedQuantity);
        Assert.Empty(await PaymentsOf(orderId));

        // The answer was lost: sending the sale again shows the same QR code.
        var again = await Json(await Sell(till.Client, product.Id, 2, id: id));
        Assert.True(again.GetProperty("replayed").GetBoolean());
        Assert.Equal(payload, again.GetProperty("vietQr").GetProperty("payload").GetString());
    }

    [Fact]
    public async Task Confirming_a_transfer_twice_records_one_payment_and_takes_the_stock_once()
    {
        await SetVietQr(Bin, Account);
        var till = await OpenTill();
        var product = await StockedProduct(till.WarehouseId, 10, 180_000);
        var orderId = (await Json(await Sell(till.Client, product.Id, 2))).GetProperty("orderId").GetInt64();

        var answers = await Task.WhenAll(Confirm(till.Client, orderId, "FT2635012345"), Confirm(till.Client, orderId, "FT2635012345"));

        Assert.All(answers, x => Assert.Equal(HttpStatusCode.OK, x.StatusCode));
        var results = await Task.WhenAll(answers.Select(Json));
        Assert.Equal(1, results.Count(x => !x.GetProperty("replayed").GetBoolean()));
        Assert.All(results, x => Assert.Equal((int)OrderStatus.Complete, x.GetProperty("status").GetInt32()));

        var payment = Assert.Single(await PaymentsOf(orderId));
        Assert.Equal(PosPaymentMethods.VietQr, payment.PaymentMethod);
        Assert.Equal(360_000, payment.Amount);
        Assert.Equal("FT2635012345", payment.GatewayTransactionId);
        Assert.Equal(PaymentStatus.Succeeded, payment.Status);
        Assert.Equal(OrderStatus.Complete, (await OrderOf(orderId)).OrderStatus);

        var stock = await StockOf(till.WarehouseId, product.Id);
        Assert.Equal(8, stock.Quantity);
        Assert.Equal(0, stock.ReservedQuantity);

        // A paid order cannot be cancelled at the register.
        Assert.Equal(PosErrors.OrderAlreadyPaid, await Code(await Cancel(till.Client, orderId)));
    }

    [Fact]
    public async Task Cancelling_a_transfer_releases_the_held_stock()
    {
        await SetVietQr(Bin, Account);
        var till = await OpenTill();
        var product = await StockedProduct(till.WarehouseId, 10, 100_000);
        var orderId = (await Json(await Sell(till.Client, product.Id, 3))).GetProperty("orderId").GetInt64();
        Assert.Equal(3, (await StockOf(till.WarehouseId, product.Id)).ReservedQuantity);

        var response = await Cancel(till.Client, orderId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal((int)OrderStatus.Canceled, (await Json(response)).GetProperty("status").GetInt32());
        Assert.Equal(OrderStatus.Canceled, (await OrderOf(orderId)).OrderStatus);
        var stock = await StockOf(till.WarehouseId, product.Id);
        Assert.Equal(10, stock.Quantity);
        Assert.Equal(0, stock.ReservedQuantity);
        Assert.Empty(await PaymentsOf(orderId));

        Assert.True((await Json(await Cancel(till.Client, orderId))).GetProperty("replayed").GetBoolean());
        Assert.Equal(PosErrors.OrderNotPendingTransfer, await Code(await Confirm(till.Client, orderId)));

        // The cart is paid in cash instead: a new order.
        var cash = await Sell(till.Client, product.Id, 3, "cash", tendered: 300_000);
        Assert.Equal(HttpStatusCode.Created, cash.StatusCode);
        Assert.NotEqual(orderId, (await Json(cash)).GetProperty("orderId").GetInt64());
    }

    [Fact]
    public async Task A_cash_order_cannot_be_cancelled_and_another_registers_order_is_not_found()
    {
        await SetVietQr(Bin, Account);
        var till = await OpenTill();
        var other = await OpenTill();
        var product = await StockedProduct(till.WarehouseId, 10, 100_000);
        var cashOrder = (await Json(await Sell(till.Client, product.Id, 1, "cash", tendered: 100_000))).GetProperty("orderId").GetInt64();
        var transferOrder = (await Json(await Sell(till.Client, product.Id, 1))).GetProperty("orderId").GetInt64();

        Assert.Equal(PosErrors.OrderAlreadyPaid, await Code(await Cancel(till.Client, cashOrder)));
        Assert.Equal(PosErrors.OrderNotPendingTransfer, await Code(await Confirm(till.Client, cashOrder)));

        var foreignConfirm = await Confirm(other.Client, transferOrder);
        Assert.Equal(HttpStatusCode.NotFound, foreignConfirm.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Cancel(other.Client, transferOrder)).StatusCode);
        Assert.Equal(OrderStatus.PendingPayment, (await OrderOf(transferOrder)).OrderStatus);
    }

    [Fact]
    public async Task The_shift_cannot_close_while_a_transfer_is_awaited()
    {
        await SetVietQr(Bin, Account);
        var till = await OpenTill();
        var product = await StockedProduct(till.WarehouseId, 10, 100_000);
        var orderId = (await Json(await Sell(till.Client, product.Id, 1))).GetProperty("orderId").GetInt64();

        var close = await till.Client.PostAsJsonAsync("pos/v1/shifts/current/close", new { countedCash = 0 });

        Assert.Equal((HttpStatusCode)422, close.StatusCode);
        var problem = await Json(close);
        Assert.Equal(PosErrors.ShiftHasPendingPayments, problem.GetProperty("code").GetString());
        Assert.Equal([orderId], problem.GetProperty("orderIds").EnumerateArray().Select(x => x.GetInt64()));

        Assert.Equal(HttpStatusCode.OK, (await Confirm(till.Client, orderId)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await till.Client.PostAsJsonAsync("pos/v1/shifts/current/close", new { countedCash = 0 })).StatusCode);
    }

    [Fact]
    public async Task A_new_receiving_account_reaches_the_register_through_the_settings_notification()
    {
        await SetVietQr(Bin, Account);
        var till = await OpenTill();
        var product = await StockedProduct(till.WarehouseId, 5, 100_000);

        // Saved like the back office does, without reloading this host: only the "settings" notification tells it.
        await factory.InScope(async services =>
        {
            var db = services.GetRequiredService<VibeDbContext>();
            (await db.Set<AppSetting>().SingleAsync(x => x.Id == "Pos.VietQrAccountNumber")).Value = "9988776655";
            await db.SaveChangesAsync();
        });

        string account = null;
        for (var attempt = 0; attempt < 50 && account != "9988776655"; attempt++)
        {
            await Task.Delay(100);
            var methods = await Json(await till.Client.GetAsync("pos/v1/sales/payment-methods"));
            account = methods[1].GetProperty("accountNumber").GetString();
        }

        Assert.Equal("9988776655", account);
        var sale = await Json(await Sell(till.Client, product.Id, 1));
        Assert.Contains("9988776655", sale.GetProperty("vietQr").GetProperty("payload").GetString());
    }
}
