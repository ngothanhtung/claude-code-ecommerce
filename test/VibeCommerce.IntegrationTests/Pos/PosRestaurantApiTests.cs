using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Pos.Models;
using VibeCommerce.Module.Pos.Services;
using Xunit;
using static VibeCommerce.IntegrationTests.Pos.PosTestHelpers;

namespace VibeCommerce.IntegrationTests.Pos;

/// <summary>Restaurant registers (spec <c>pos-restaurant</c>): tabs, kitchen rounds and tickets, split bills, service charge.</summary>
[Collection(PosCollection.Name)]
public class PosRestaurantApiTests(PosApiFactory factory)
{
    private sealed record Menu(Product Dish, Product Drink, Product Topping, long StationId, long SizeGroupId, long SmallId, long LargeId,
        long ToppingGroupId, long ToppingOptionId);

    private sealed record Restaurant(PosRegister Register, HttpClient Client, PosTable T1, PosTable T2);

    private Task<T> Db<T>(Func<VibeDbContext, IServiceProvider, Task<T>> action) =>
        factory.InScope(services => action(services.GetRequiredService<VibeDbContext>(), services));

    private Task SetSettings(params (string Key, string Value)[] settings) =>
        factory.InScope(async services =>
        {
            var db = services.GetRequiredService<VibeDbContext>();
            foreach (var (key, value) in settings)
            {
                var row = await db.Set<AppSetting>().SingleOrDefaultAsync(x => x.Id == key);
                if (row == null)
                {
                    db.Add(new AppSetting(key) { Module = "Pos", Value = value });
                }
                else
                {
                    row.Value = value;
                }
            }

            await db.SaveChangesAsync();
            ((IConfigurationRoot)services.GetRequiredService<IConfiguration>()).Reload();
        });

    /// <summary>A restaurant register with two tables, a signed-in cashier and an open shift; 10% service charge on dine-in.</summary>
    private async Task<Restaurant> OpenRestaurant()
    {
        await SetSettings(("Pos.ServiceChargePercent", "10"), ("Pos.ServiceChargeDineInOnly", "true"));
        var register = await Register(factory);
        var (t1, t2) = await Db(async (db, services) =>
        {
            var result = await services.GetRequiredService<IPosRegisterService>().Update(register.Id,
                new PosRegisterInput(register.Name, register.Code, register.WarehouseId, Template: PosRegisterTemplate.Restaurant));
            Assert.True(result.Success, result.Error);
            var t1 = new PosTable { RegisterId = register.Id, Name = "T1", Seats = 4 };
            var t2 = new PosTable { RegisterId = register.Id, Name = "T2", Seats = 2, DisplayOrder = 1 };
            db.AddRange(t1, t2);
            await db.SaveChangesAsync();
            return (t1, t2);
        });
        var (_, _, client) = await Cashier(factory, register.Id);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("pos/v1/shifts", new { openingCash = 0 })).StatusCode);
        return new Restaurant(register, client, t1, t2);
    }

    /// <summary>
    /// A dish (100,000) in a category of its own routed to a station, with a required size (free) and an optional topping
    /// (an add-on product at 10,000); a drink (30,000) with no category or options.
    /// </summary>
    private Task<Menu> MakeMenu() =>
        Db(async (db, _) =>
        {
            var dish = await TestData.Product(db, 100_000);
            var drink = await TestData.Product(db, 30_000);
            var topping = await TestData.Product(db, 10_000);
            var name = TestData.Unique("mon");
            var category = new Category { Name = name, Slug = name, IsPublished = true };
            db.Add(category);
            await db.SaveChangesAsync();
            db.Add(new ProductCategory { CategoryId = category.Id, ProductId = dish.Id });

            var station = new PosKitchenStation { Name = "Bếp " + name, DisplayOrder = 5 };
            station.Categories.Add(new PosKitchenStationCategory { CategoryId = category.Id });
            var size = new PosModifierGroup { Name = "Cỡ", MinSelect = 1, MaxSelect = 1 };
            size.Options.Add(new PosModifierOption { Name = "Nhỏ", DisplayOrder = 0 });
            size.Options.Add(new PosModifierOption { Name = "Lớn", DisplayOrder = 1 });
            size.Products.Add(new PosModifierGroupProduct { ProductId = dish.Id });
            var toppings = new PosModifierGroup { Name = "Thêm", MinSelect = 0, MaxSelect = 0, DisplayOrder = 1 };
            toppings.Options.Add(new PosModifierOption { Name = "Trứng", ProductId = topping.Id });
            toppings.Categories.Add(new PosModifierGroupCategory { CategoryId = category.Id });
            db.AddRange(station, size, toppings);
            await db.SaveChangesAsync();
            return new Menu(dish, drink, topping, station.Id, size.Id, size.Options[0].Id, size.Options[1].Id, toppings.Id, toppings.Options[0].Id);
        });

    private static Task<HttpResponseMessage> OpenTab(HttpClient client, object body) => client.PostAsJsonAsync("pos/v1/tabs", body);

    private static async Task<long> OpenTabId(HttpClient client, object body)
    {
        var response = await OpenTab(client, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await Json(response)).GetProperty("id").GetInt64();
    }

    private static object DishLine(Menu menu, int quantity, bool topping = false, long? size = null) => new
    {
        productId = menu.Dish.Id,
        quantity,
        note = "ít cay",
        options = topping
            ? new object[] { new { groupId = menu.SizeGroupId, optionId = size ?? menu.LargeId }, new { groupId = menu.ToppingGroupId, optionId = menu.ToppingOptionId } }
            : [new { groupId = menu.SizeGroupId, optionId = size ?? menu.SmallId }]
    };

    private static Task<HttpResponseMessage> Send(HttpClient client, long tabId, Guid batchId, params object[] lines) =>
        client.PostAsJsonAsync($"pos/v1/tabs/{tabId}/send", new { batchId, lines });

    private static Task<HttpResponseMessage> Pay(HttpClient client, long tabId, object[] lines, string method = "cash", decimal? tendered = 1_000_000, Guid? id = null) =>
        client.PostAsJsonAsync($"pos/v1/tabs/{tabId}/pay", new { clientSaleId = id ?? Guid.NewGuid(), lines, payment = new { method, tendered } });

    private static JsonElement Line(JsonElement tab, long productId) =>
        tab.GetProperty("lines").EnumerateArray().First(x => x.GetProperty("productId").GetInt64() == productId);

    [Fact]
    public async Task A_retail_register_has_no_restaurant_endpoints()
    {
        var (_, _, client) = await Cashier(factory);

        var floor = await client.GetAsync("pos/v1/floor");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, floor.StatusCode);
        Assert.Equal(PosErrors.NotRestaurant, await Code(floor));
        var me = await Json(await client.GetAsync("pos/v1/auth/me"));
        Assert.Equal("retail", me.GetProperty("register").GetProperty("template").GetString());
    }

    [Fact]
    public async Task A_dine_in_tab_is_sent_in_rounds_moved_and_paid_in_two_bills_with_the_service_charge()
    {
        var shop = await OpenRestaurant();
        var menu = await MakeMenu();
        var client = shop.Client;
        Assert.Equal("restaurant", (await Json(await client.GetAsync("pos/v1/auth/me"))).GetProperty("register").GetProperty("template").GetString());

        var tabId = await OpenTabId(client, new { type = 1, tableId = shop.T1.Id, guests = 3 });
        var taken = await OpenTab(client, new { type = 1, tableId = shop.T1.Id, guests = 2 });
        Assert.Equal(PosErrors.TableOccupied, await Code(taken));

        // The size is required.
        var noSize = await Send(client, tabId, Guid.NewGuid(), new { productId = menu.Dish.Id, quantity = 1 });
        Assert.Equal(PosErrors.ModifierRequired, await Code(noSize));

        var batch = Guid.NewGuid();
        var sent = await Send(client, tabId, batch, DishLine(menu, 2, topping: true), new { productId = menu.Drink.Id, quantity = 1 });
        Assert.Equal(HttpStatusCode.OK, sent.StatusCode);
        var change = await Json(sent);
        var tickets = change.GetProperty("tickets").EnumerateArray().ToList();
        var kitchen = tickets.Single(x => x.GetProperty("stationId").ValueKind == JsonValueKind.Number && x.GetProperty("stationId").GetInt64() == menu.StationId);
        // The drink goes to the first station, which may be this one.
        var item = kitchen.GetProperty("items").EnumerateArray().Single(x => x.GetProperty("quantity").GetInt32() == 2);
        Assert.Equal(2, item.GetProperty("quantity").GetInt32());
        Assert.Equal(new[] { "Lớn", "Trứng" }, item.GetProperty("options").EnumerateArray().Select(x => x.GetString()));
        Assert.Equal("Bàn T1", kitchen.GetProperty("tabLabel").GetString());
        var dishLine = Line(change.GetProperty("tab"), menu.Dish.Id);
        Assert.Equal(110_000, dishLine.GetProperty("unitPrice").GetDecimal());

        // The same round again adds nothing.
        var again = await Json(await Send(client, tabId, batch, DishLine(menu, 2, topping: true)));
        Assert.True(again.GetProperty("replayed").GetBoolean());
        Assert.Equal(2, again.GetProperty("tab").GetProperty("lines").GetArrayLength());

        // Voiding needs a reason and makes a void ticket.
        var drinkLineId = Line(change.GetProperty("tab"), menu.Drink.Id).GetProperty("id").GetInt64();
        Assert.Equal(PosErrors.VoidReasonRequired,
            await Code(await client.PostAsJsonAsync($"pos/v1/tabs/{tabId}/lines/{drinkLineId}/void", new { quantity = 1, reason = " " })));
        var voided = await Json(await client.PostAsJsonAsync($"pos/v1/tabs/{tabId}/lines/{drinkLineId}/void", new { quantity = 1, reason = "Khách đổi ý" }));
        Assert.Equal((int)PosKitchenTicketKind.Void, Assert.Single(voided.GetProperty("tickets").EnumerateArray()).GetProperty("kind").GetInt32());
        Assert.Equal(0, Line(voided.GetProperty("tab"), menu.Drink.Id).GetProperty("remaining").GetInt32());

        // Whole bill: 2 × (100,000 + 10,000) + 10% service.
        var quote = await Json(await client.PostAsJsonAsync($"pos/v1/tabs/{tabId}/quote", new { lines = Array.Empty<object>() }));
        Assert.Equal(22_000, quote.GetProperty("serviceCharge").GetDecimal());
        Assert.Equal(242_000, quote.GetProperty("total").GetDecimal());

        // First bill: one dish (with its topping).
        var dishLineId = dishLine.GetProperty("id").GetInt64();
        var first = await Pay(client, tabId, [new { lineId = dishLineId, quantity = 1 }]);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var firstBody = await Json(first);
        Assert.Equal(121_000, firstBody.GetProperty("sale").GetProperty("total").GetDecimal());
        Assert.Equal((int)PosTabStatus.Open, firstBody.GetProperty("tab").GetProperty("status").GetInt32());
        Assert.Equal(1, Line(firstBody.GetProperty("tab"), menu.Dish.Id).GetProperty("remaining").GetInt32());

        // Moving to T2 frees T1 and tells the kitchen.
        var moved = await Json(await client.PostAsJsonAsync($"pos/v1/tabs/{tabId}/move", new { tableId = shop.T2.Id }));
        Assert.Equal("Bàn T2", moved.GetProperty("tab").GetProperty("label").GetString());
        Assert.Contains(moved.GetProperty("tickets").EnumerateArray(), x => x.GetProperty("kind").GetInt32() == (int)PosKitchenTicketKind.Move);
        var floor = await Json(await client.GetAsync("pos/v1/floor"));
        var tables = floor.GetProperty("tables").EnumerateArray().ToDictionary(x => x.GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Null, tables["T1"].GetProperty("tab").ValueKind);
        Assert.Equal(tabId, tables["T2"].GetProperty("tab").GetProperty("id").GetInt64());

        // Second bill: what is left; the tab closes.
        var second = await Json(await Pay(client, tabId, []));
        var orderId = second.GetProperty("sale").GetProperty("orderId").GetInt64();
        Assert.Equal(121_000, second.GetProperty("sale").GetProperty("total").GetDecimal());
        Assert.Equal((int)PosTabStatus.Closed, second.GetProperty("tab").GetProperty("status").GetInt32());
        Assert.Equal(PosErrors.TabNotOpen, await Code(await Pay(client, tabId, [])));

        await Db(async (db, _) =>
        {
            var order = await TestData.Fresh<Order>(db).Include(x => x.OrderItems).SingleAsync(x => x.Id == orderId);
            Assert.Equal(11_000, order.ServiceChargeAmount);
            Assert.Equal(121_000, order.OrderTotal);
            Assert.Equal(OrderStatus.Complete, order.OrderStatus);
            Assert.Equal(new[] { menu.Dish.Id, menu.Topping.Id }.Order(), order.OrderItems.Select(x => x.ProductId).Order());
            var sale = await TestData.Fresh<PosSale>(db).SingleAsync(x => x.OrderId == orderId);
            Assert.Equal(tabId, sale.TabId);
            return 0;
        });

        var receipt = await Json(await client.GetAsync($"pos/v1/sales/{orderId}/receipt"));
        Assert.Equal(11_000, receipt.GetProperty("serviceCharge").GetDecimal());
        Assert.Equal("Bàn T2", receipt.GetProperty("tabLabel").GetString());
        Assert.Equal(3, receipt.GetProperty("guests").GetInt32());
    }

    [Fact]
    public async Task A_cancelled_transfer_gives_the_items_back_to_the_tab()
    {
        await SetSettings(("Pos.VietQrBankBin", "970436"), ("Pos.VietQrAccountNumber", "0123456789"), ("Pos.VietQrAccountName", "CUA HANG VIBE"),
            ("Pos.VietQrContentPrefix", "VIBE"));
        var shop = await OpenRestaurant();
        var menu = await MakeMenu();
        var client = shop.Client;
        var tabId = await OpenTabId(client, new { type = 2, guests = 0, contactName = "Chị Lan" });
        await Send(client, tabId, Guid.NewGuid(), DishLine(menu, 1));

        var pending = await Json(await Pay(client, tabId, [], method: "vietqr", tendered: null));
        var orderId = pending.GetProperty("sale").GetProperty("orderId").GetInt64();
        // Takeaway: no service charge.
        Assert.Equal(100_000, pending.GetProperty("sale").GetProperty("total").GetDecimal());
        Assert.Equal(orderId, Assert.Single(pending.GetProperty("tab").GetProperty("pendingOrderIds").EnumerateArray()).GetInt64());
        Assert.Equal(PosErrors.TabNothingToPay, await Code(await Pay(client, tabId, [])));

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"pos/v1/sales/{orderId}/cancel-transfer", null)).StatusCode);
        var tab = await Json(await client.GetAsync($"pos/v1/tabs/{tabId}"));
        Assert.Equal(1, Line(tab, menu.Dish.Id).GetProperty("remaining").GetInt32());
        Assert.Empty(tab.GetProperty("pendingOrderIds").EnumerateArray());

        var paid = await Json(await Pay(client, tabId, []));
        Assert.Equal((int)PosTabStatus.Closed, paid.GetProperty("tab").GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task Merging_moves_the_items_and_a_tab_with_nothing_sent_can_be_cancelled()
    {
        var shop = await OpenRestaurant();
        var menu = await MakeMenu();
        var client = shop.Client;
        var a = await OpenTabId(client, new { type = 1, tableId = shop.T1.Id, guests = 2 });
        var b = await OpenTabId(client, new { type = 1, tableId = shop.T2.Id, guests = 3 });
        await Send(client, a, Guid.NewGuid(), new { productId = menu.Drink.Id, quantity = 2 });
        await Send(client, b, Guid.NewGuid(), new { productId = menu.Drink.Id, quantity = 1 });

        var merged = await Json(await client.PostAsJsonAsync($"pos/v1/tabs/{a}/merge", new { intoTabId = b }));

        Assert.Equal(b, merged.GetProperty("tab").GetProperty("id").GetInt64());
        Assert.Equal(5, merged.GetProperty("tab").GetProperty("guests").GetInt32());
        Assert.Equal(2, merged.GetProperty("tab").GetProperty("lines").GetArrayLength());
        var source = await Json(await client.GetAsync($"pos/v1/tabs/{a}"));
        Assert.Equal((int)PosTabStatus.Merged, source.GetProperty("status").GetInt32());
        Assert.Equal(b, source.GetProperty("mergedIntoTabId").GetInt64());

        // T1 is free again: a tab opened by mistake is cancelled without a reason while nothing was sent.
        var c = await OpenTabId(client, new { type = 1, tableId = shop.T1.Id, guests = 1 });
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"pos/v1/tabs/{c}/cancel", new { })).StatusCode);
        Assert.Equal(PosErrors.TabHasUnpaidItems, await Code(await client.PostAsJsonAsync($"pos/v1/tabs/{b}/cancel", new { reason = "x" })));
    }

    [Fact]
    public async Task Delivery_needs_a_contact_and_address()
    {
        var shop = await OpenRestaurant();

        var missing = await OpenTab(shop.Client, new { type = 3, contactName = "Anh Minh" });
        var ok = await OpenTab(shop.Client, new { type = 3, contactName = "Anh Minh", contactPhone = "0901234567", deliveryAddress = "12 Lý Tự Trọng" });

        Assert.Equal(PosErrors.TabContactRequired, await Code(missing));
        Assert.Equal(HttpStatusCode.Created, ok.StatusCode);
        Assert.StartsWith("Giao hàng #", (await Json(ok)).GetProperty("label").GetString());
    }
}
