using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Payments.Models;
using VibeCommerce.Module.Pos.Models;
using VibeCommerce.Module.Pos.Services;
using VibeCommerce.Module.Pricing.Models;
using VibeCommerce.Module.ShoppingCart.Models;
using Xunit;
using static VibeCommerce.IntegrationTests.Pos.PosTestHelpers;

namespace VibeCommerce.IntegrationTests.Pos;

/// <summary>Cash sales (spec <c>pos-sales</c> and "Thanh toán tiền mặt" of <c>pos-payments</c>) over PostgreSQL.</summary>
[Collection(PosCollection.Name)]
public class PosSellApiTests(PosApiFactory factory)
{
    private sealed record Till(PosRegister Register, PairedDevice Device, User Cashier, HttpClient Client);

    /// <summary>A register with its own warehouse, a signed-in cashier and an open shift.</summary>
    private async Task<Till> OpenTill()
    {
        var register = await Register(factory);
        var (device, cashier, client) = await Cashier(factory, register.Id);
        var opened = await client.PostAsJsonAsync("pos/v1/shifts", new { openingCash = 500_000 });
        Assert.Equal(HttpStatusCode.Created, opened.StatusCode);
        return new Till(register, device, cashier, client);
    }

    private Task<T> Db<T>(Func<VibeDbContext, IServiceProvider, Task<T>> action) =>
        factory.InScope(services => action(services.GetRequiredService<VibeDbContext>(), services));

    private Task<Product> StockedProduct(long warehouseId, int quantity, decimal price = 100_000) =>
        Db(async (db, services) =>
        {
            var product = await TestData.Product(db, price, trackStock: true);
            await TestData.Receive(services, warehouseId, product.Id, quantity);
            return product;
        });

    private static object CashSale(Guid id, long productId, int quantity, decimal tendered, long? customerId = null, string coupon = null) => new
    {
        clientSaleId = id,
        lines = new[] { new { productId, quantity } },
        customerId,
        couponCode = coupon,
        payment = new { method = "cash", tendered }
    };

    private static Task<HttpResponseMessage> Sell(HttpClient client, object body) => client.PostAsJsonAsync("pos/v1/sales", body);

    private Task<Stock> StockOf(long warehouseId, long productId) =>
        Db((db, _) => TestData.Fresh<Stock>(db).SingleAsync(x => x.WarehouseId == warehouseId && x.ProductId == productId));

    [Fact]
    public async Task A_cash_sale_completes_the_order_and_takes_the_stock_from_the_registers_warehouse_only()
    {
        var till = await OpenTill();
        var product = await StockedProduct(till.Register.WarehouseId, 10, 180_000);
        var other = await Db(async (db, services) =>
        {
            var warehouse = await TestData.Warehouse(db, priority: -100);
            await TestData.Receive(services, warehouse.Id, product.Id, 30);
            return warehouse;
        });

        var response = await Sell(till.Client, CashSale(Guid.NewGuid(), product.Id, 2, 500_000));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var sale = await Json(response);
        var orderId = sale.GetProperty("orderId").GetInt64();
        Assert.Equal(360_000, sale.GetProperty("total").GetDecimal());
        Assert.Equal(500_000, sale.GetProperty("tendered").GetDecimal());
        Assert.Equal(140_000, sale.GetProperty("change").GetDecimal());
        Assert.Equal((int)OrderStatus.Complete, sale.GetProperty("status").GetInt32());
        Assert.False(sale.GetProperty("replayed").GetBoolean());

        var stock = await StockOf(till.Register.WarehouseId, product.Id);
        Assert.Equal(8, stock.Quantity);
        Assert.Equal(0, stock.ReservedQuantity);
        Assert.Equal(30, (await StockOf(other.Id, product.Id)).Quantity);

        await Db(async (db, _) =>
        {
            var order = await TestData.Fresh<Order>(db).Include(x => x.ShippingAddress).SingleAsync(x => x.Id == orderId);
            Assert.Equal(OrderStatus.Complete, order.OrderStatus);
            Assert.Equal(SalesChannel.Pos, order.SalesChannel);
            Assert.Equal(till.Register.WarehouseId, order.StockWarehouseId);
            Assert.Equal(PosPaymentMethods.Cash, order.PaymentMethod);
            Assert.Equal("InStore", order.ShippingMethod);
            Assert.Equal(0, order.ShippingFeeAmount);
            Assert.Equal(till.Cashier.Id, order.CreatedById);
            Assert.Equal(WalkInCustomer.FullName, order.ShippingAddress.ContactName);

            var payment = await TestData.Fresh<Payment>(db).SingleAsync(x => x.OrderId == orderId);
            Assert.Equal(360_000, payment.Amount);
            Assert.Equal(PaymentStatus.Succeeded, payment.Status);
            Assert.Equal(PosPaymentMethods.Cash, payment.PaymentMethod);

            var posSale = await TestData.Fresh<PosSale>(db).SingleAsync(x => x.OrderId == orderId);
            Assert.Equal(till.Register.Id, posSale.RegisterId);
            Assert.Equal(till.Device.DeviceId, posSale.DeviceId);
            Assert.Equal(till.Cashier.Id, posSale.CashierId);

            var sold = await TestData.Fresh<StockMovement>(db)
                .Where(x => x.OrderId == orderId && x.Type == StockMovementType.Sale)
                .ToListAsync();
            Assert.Equal(till.Register.WarehouseId, Assert.Single(sold).WarehouseId);
            Assert.Equal(-2, sold[0].Quantity);
            Assert.False(await TestData.Fresh<StockMovement>(db).AnyAsync(x => x.OrderId == orderId && x.WarehouseId == other.Id));
            return 0;
        });

        // The shift's expected cash counts the sale.
        var shift = await Json(await till.Client.GetAsync("pos/v1/shifts/current"));
        Assert.Equal(860_000, shift.GetProperty("report").GetProperty("expectedCash").GetDecimal());
    }

    [Fact]
    public async Task Sending_the_same_sale_again_returns_the_first_order_and_takes_the_stock_once()
    {
        var till = await OpenTill();
        var product = await StockedProduct(till.Register.WarehouseId, 5);
        var id = Guid.NewGuid();

        var first = await Json(await Sell(till.Client, CashSale(id, product.Id, 2, 200_000)));
        var again = await Sell(till.Client, CashSale(id, product.Id, 2, 200_000));

        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        var replay = await Json(again);
        Assert.True(replay.GetProperty("replayed").GetBoolean());
        Assert.Equal(first.GetProperty("orderId").GetInt64(), replay.GetProperty("orderId").GetInt64());
        Assert.Equal(3, (await StockOf(till.Register.WarehouseId, product.Id)).Quantity);
        Assert.Equal(1, await Db((db, _) => TestData.Fresh<PosSale>(db).CountAsync(x => x.ClientSaleId == id)));
    }

    [Fact]
    public async Task Two_copies_of_a_sale_sent_together_make_one_order()
    {
        var till = await OpenTill();
        var product = await StockedProduct(till.Register.WarehouseId, 10);
        var id = Guid.NewGuid();
        var ordersBefore = await Db((db, _) => TestData.Fresh<Order>(db).CountAsync());

        var responses = await Task.WhenAll(
            Sell(till.Client, CashSale(id, product.Id, 1, 100_000)),
            Sell(till.Client, CashSale(id, product.Id, 1, 100_000)),
            Sell(till.Client, CashSale(id, product.Id, 1, 100_000)));

        var sales = await Task.WhenAll(responses.Select(Json));
        Assert.All(responses, x => Assert.True(x.IsSuccessStatusCode, x.StatusCode.ToString()));
        Assert.Single(sales.Select(x => x.GetProperty("orderId").GetInt64()).Distinct());
        Assert.Equal(1, sales.Count(x => !x.GetProperty("replayed").GetBoolean()));
        Assert.Equal(ordersBefore + 1, await Db((db, _) => TestData.Fresh<Order>(db).CountAsync()));
        Assert.Equal(9, (await StockOf(till.Register.WarehouseId, product.Id)).Quantity);
    }

    [Fact]
    public async Task Reusing_a_sale_id_for_another_cart_is_a_conflict()
    {
        var till = await OpenTill();
        var product = await StockedProduct(till.Register.WarehouseId, 5);
        var id = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Created, (await Sell(till.Client, CashSale(id, product.Id, 1, 100_000))).StatusCode);

        var response = await Sell(till.Client, CashSale(id, product.Id, 2, 200_000));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(PosErrors.SaleIdConflict, await Code(response));
        Assert.Equal(4, (await StockOf(till.Register.WarehouseId, product.Id)).Quantity);
    }

    [Fact]
    public async Task Too_little_cash_is_refused_without_an_order()
    {
        var till = await OpenTill();
        var product = await StockedProduct(till.Register.WarehouseId, 5, 180_000);
        var ordersBefore = await Db((db, _) => TestData.Fresh<Order>(db).CountAsync());

        var response = await Sell(till.Client, CashSale(Guid.NewGuid(), product.Id, 2, 300_000));

        Assert.Equal((HttpStatusCode)422, response.StatusCode);
        Assert.Equal(PosErrors.CashInsufficient, await Code(response));
        Assert.Equal(ordersBefore, await Db((db, _) => TestData.Fresh<Order>(db).CountAsync()));
        var stock = await StockOf(till.Register.WarehouseId, product.Id);
        Assert.Equal(5, stock.Quantity);
        Assert.Equal(0, stock.ReservedQuantity);
    }

    [Fact]
    public async Task A_product_sold_out_at_the_register_is_refused_with_what_is_left()
    {
        var till = await OpenTill();
        var product = await StockedProduct(till.Register.WarehouseId, 1);
        await Db(async (db, services) =>
        {
            // Plenty elsewhere: only the register's warehouse counts.
            var online = await TestData.Warehouse(db);
            await TestData.Receive(services, online.Id, product.Id, 50);
            return 0;
        });
        var ordersBefore = await Db((db, _) => TestData.Fresh<Order>(db).CountAsync());

        var response = await Sell(till.Client, CashSale(Guid.NewGuid(), product.Id, 2, 1_000_000));

        Assert.Equal((HttpStatusCode)422, response.StatusCode);
        var problem = await Json(response);
        Assert.Equal(PosErrors.OutOfStock, problem.GetProperty("code").GetString());
        var shortage = problem.GetProperty("shortages")[0];
        Assert.Equal(product.Id, shortage.GetProperty("productId").GetInt64());
        Assert.Equal(1, shortage.GetProperty("available").GetInt32());
        Assert.Equal(ordersBefore, await Db((db, _) => TestData.Fresh<Order>(db).CountAsync()));
    }

    [Fact]
    public async Task A_registered_customer_earns_reward_points_and_the_walk_in_customer_does_not()
    {
        var till = await OpenTill();
        var product = await StockedProduct(till.Register.WarehouseId, 10, 200_000);
        var customer = await Db(async (db, _) =>
        {
            // A registered account: role "customer" (reward points skip accounts without one, like guests).
            var user = await TestData.Customer(db, "Khách có điểm");
            db.Add(new UserRole { UserId = user.Id, RoleId = 2 });
            await db.SaveChangesAsync();
            return user;
        });

        var mine = await Json(await Sell(till.Client, CashSale(Guid.NewGuid(), product.Id, 2, 400_000, customer.Id)));
        var walkIn = await Json(await Sell(till.Client, CashSale(Guid.NewGuid(), product.Id, 2, 400_000)));

        await Db(async (db, _) =>
        {
            var earned = await TestData.Fresh<RewardPointsHistory>(db)
                .Where(x => x.OrderId == mine.GetProperty("orderId").GetInt64() && x.Points > 0)
                .SumAsync(x => x.Points);
            Assert.True(earned > 0, "the registered customer earns points");
            Assert.False(await TestData.Fresh<RewardPointsHistory>(db).AnyAsync(x => x.OrderId == walkIn.GetProperty("orderId").GetInt64()));
            return 0;
        });
    }

    [Fact]
    public async Task A_referred_customer_buying_at_the_counter_brings_the_affiliate_nothing()
    {
        var till = await OpenTill();
        var product = await StockedProduct(till.Register.WarehouseId, 10, 200_000);
        var customer = await Db(async (db, _) =>
        {
            var seeded = await TestData.SeededAddress(db);
            var affiliate = new Affiliate
            {
                Address = new Address { AddressLine1 = seeded.AddressLine1, ContactName = "CTV thử", CountryId = seeded.CountryId, StateOrProvinceId = seeded.StateOrProvinceId },
                Email = TestData.Unique("ctv") + "@test.local",
                FriendlyUrlName = TestData.Unique("ctv"),
                Status = AffiliateStatus.Active,
                CreatedOn = DateTimeOffset.UtcNow,
                LatestUpdatedOn = DateTimeOffset.UtcNow
            };
            db.Add(affiliate);
            await db.SaveChangesAsync();
            var user = await TestData.Customer(db, "Khách được giới thiệu");
            var tracked = await db.Users.SingleAsync(x => x.Id == user.Id);
            tracked.AffiliateId = affiliate.Id;
            tracked.AffiliateAssignedOn = DateTimeOffset.UtcNow;
            db.Add(new CartItem { CustomerId = user.Id, ProductId = product.Id, Quantity = 1, CreatedOn = DateTimeOffset.UtcNow, LatestUpdatedOn = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
            return user;
        });

        var sale = await Json(await Sell(till.Client, CashSale(Guid.NewGuid(), product.Id, 1, 200_000, customer.Id)));

        var orderId = sale.GetProperty("orderId").GetInt64();
        await Db(async (db, _) =>
        {
            Assert.Null((await TestData.Fresh<Order>(db).SingleAsync(x => x.Id == orderId)).AffiliateId);
            Assert.False(await TestData.Fresh<AffiliateCommission>(db).AnyAsync(x => x.OrderId == orderId));
            // The customer's online cart is not touched by a sale at the counter.
            Assert.True(await TestData.Fresh<CartItem>(db).AnyAsync(x => x.CustomerId == customer.Id && x.ProductId == product.Id));
            return 0;
        });
    }

    [Fact]
    public async Task Only_the_cashier_whose_shift_is_open_can_sell_and_bad_requests_are_refused()
    {
        var till = await OpenTill();
        var product = await StockedProduct(till.Register.WarehouseId, 5);
        var (_, _, other) = await Cashier(factory, till.Register.Id);

        var notMine = await Sell(other, CashSale(Guid.NewGuid(), product.Id, 1, 100_000));
        Assert.Equal(PosErrors.ShiftNotOpen, await Code(notMine));

        var noId = await Sell(till.Client, CashSale(Guid.Empty, product.Id, 1, 100_000));
        Assert.Equal(PosErrors.SaleIdRequired, await Code(noId));

        var badMethod = await Sell(till.Client, new
        {
            clientSaleId = Guid.NewGuid(),
            lines = new[] { new { productId = product.Id, quantity = 1 } },
            payment = new { method = "card" }
        });
        Assert.Equal(PosErrors.PaymentMethodInvalid, await Code(badMethod));

        var gone = await Db(async (db, _) =>
        {
            var p = await TestData.Product(db, 10_000);
            var tracked = await db.Set<Product>().SingleAsync(x => x.Id == p.Id);
            tracked.IsPublished = false;
            await db.SaveChangesAsync();
            return p;
        });
        var unsellable = await Sell(till.Client, CashSale(Guid.NewGuid(), gone.Id, 1, 100_000));
        Assert.Equal(PosErrors.ProductNotSellable, await Code(unsellable));
    }

    [Fact]
    public void The_request_hash_ignores_line_order_and_coupon_case_but_not_the_cart()
    {
        var a = PosSaleService.RequestHash([new PosSaleLine(2, 1), new PosSaleLine(1, 3)], 5, "sale10", PosPaymentMethods.Cash);
        var b = PosSaleService.RequestHash([new PosSaleLine(1, 3), new PosSaleLine(2, 1)], 5, " SALE10 ", PosPaymentMethods.Cash);
        Assert.Equal(a, b);
        Assert.Equal(64, a.Length);
        Assert.NotEqual(a, PosSaleService.RequestHash([new PosSaleLine(1, 3), new PosSaleLine(2, 2)], 5, "SALE10", PosPaymentMethods.Cash));
        Assert.NotEqual(a, PosSaleService.RequestHash([new PosSaleLine(1, 3), new PosSaleLine(2, 1)], 6, "SALE10", PosPaymentMethods.Cash));
        Assert.NotEqual(a, PosSaleService.RequestHash([new PosSaleLine(1, 3), new PosSaleLine(2, 1)], 5, "SALE10", PosPaymentMethods.VietQr));
    }
}
