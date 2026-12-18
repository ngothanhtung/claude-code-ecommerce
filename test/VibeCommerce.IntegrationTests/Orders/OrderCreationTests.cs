using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Module.Checkouts.Models;
using VibeCommerce.Module.Checkouts.Services;
using VibeCommerce.Module.Checkouts.ViewModels;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;
using Xunit;

namespace VibeCommerce.IntegrationTests.Orders;

/// <summary>Placing an order with the cash register options, inside a caller's transaction.</summary>
[Collection(PosCollection.Name)]
public class OrderCreationTests(PosApiFactory factory)
{
    private static readonly OrderCreateOptions AtTheCounter = new()
    {
        SalesChannel = SalesChannel.Pos,
        InStoreShipping = true,
        AttachAffiliate = false
    };

    private static async Task<Checkout> NewCheckout(System.IServiceProvider services, long customerId, long productId, int quantity = 1)
    {
        var checkouts = services.GetRequiredService<ICheckoutService>();
        return await checkouts.Create(customerId, TestData.AdminId, [new CartItemToCheckoutVm { ProductId = productId, Quantity = quantity }], null);
    }

    [Fact]
    public async Task An_order_placed_inside_a_callers_transaction_disappears_when_the_caller_rolls_back()
    {
        long orderId = 0;
        System.Guid checkoutId = default;
        await factory.InScope(async services =>
        {
            var db = services.GetRequiredService<VibeDbContext>();
            var customer = await TestData.Customer(db);
            var product = await TestData.Product(db, 100_000);
            var checkout = await NewCheckout(services, customer.Id, product.Id);
            checkoutId = checkout.Id;
            var address = await TestData.SeededAddress(db);

            await using var transaction = await db.Database.BeginTransactionAsync();
            var result = await services.GetRequiredService<IOrderService>()
                .CreateOrder(checkout.Id, "PosCash", 0, null, address, address, OrderStatus.New, AtTheCounter);

            Assert.True(result.Success, result.Error);
            orderId = result.Value.Id;
            // Still the caller's transaction: the order service joined it instead of committing its own.
            Assert.Same(transaction, db.Database.CurrentTransaction);
            await transaction.RollbackAsync();
        });

        await factory.InScope(async services =>
        {
            var db = services.GetRequiredService<VibeDbContext>();
            Assert.Null(await TestData.Find<Order>(db, orderId));
            var checkout = await TestData.Fresh<Checkout>(db).SingleAsync(x => x.Id == checkoutId);
            Assert.Null(checkout.OrderedOn);
        });
    }

    [Fact]
    public async Task An_order_without_a_callers_transaction_commits_on_its_own()
    {
        var orderId = await factory.InScope(async services =>
        {
            var db = services.GetRequiredService<VibeDbContext>();
            var customer = await TestData.Customer(db);
            var product = await TestData.Product(db, 50_000);
            var checkout = await NewCheckout(services, customer.Id, product.Id, quantity: 2);
            var address = await TestData.SeededAddress(db);
            var result = await services.GetRequiredService<IOrderService>()
                .CreateOrder(checkout.Id, "PosCash", 0, null, address, address, OrderStatus.New, AtTheCounter);
            Assert.True(result.Success, result.Error);
            return result.Value.Id;
        });

        await factory.InScope(async services =>
        {
            var order = await TestData.Find<Order>(services.GetRequiredService<VibeDbContext>(), orderId);
            Assert.NotNull(order);
            Assert.Equal(SalesChannel.Pos, order.SalesChannel);
            Assert.Equal(OrderCreateOptions.InStoreShippingMethod, order.ShippingMethod);
            Assert.Equal(0, order.ShippingFeeAmount);
            Assert.Equal(100_000, order.SubTotal);
        });
    }

    [Fact]
    public async Task A_counter_sale_is_not_tagged_with_the_customers_affiliate()
    {
        await factory.InScope(async services =>
        {
            var db = services.GetRequiredService<VibeDbContext>();
            var customer = await TestData.Customer(db);
            var affiliate = new Affiliate
            {
                Address = new Address { AddressLine1 = "1 CTV", ContactName = "CTV", CountryId = "VN", StateOrProvinceId = 79 },
                Email = TestData.Unique("a") + "@test.local",
                FriendlyUrlName = TestData.Unique("ctv"),
                Status = AffiliateStatus.Active,
                CreatedOn = System.DateTimeOffset.UtcNow,
                LatestUpdatedOn = System.DateTimeOffset.UtcNow
            };
            db.Add(affiliate);
            await db.SaveChangesAsync();
            customer.AffiliateId = affiliate.Id;
            customer.AffiliateAssignedOn = System.DateTimeOffset.UtcNow;
            await db.SaveChangesAsync();

            // An online order of this customer would be the affiliate's...
            Assert.Equal(affiliate.Id, await services.GetRequiredService<IAffiliateService>().AffiliateForOrder(customer));

            var product = await TestData.Product(db, 80_000);
            var checkout = await NewCheckout(services, customer.Id, product.Id);
            var address = await TestData.SeededAddress(db);
            var result = await services.GetRequiredService<IOrderService>()
                .CreateOrder(checkout.Id, "PosCash", 0, null, address, address, OrderStatus.New, AtTheCounter);

            // ...a sale at the counter is not.
            Assert.True(result.Success, result.Error);
            Assert.Null((await TestData.Find<Order>(db, result.Value.Id)).AffiliateId);
        });
    }
}
