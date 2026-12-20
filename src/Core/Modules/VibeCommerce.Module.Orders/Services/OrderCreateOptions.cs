using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Orders.Services;

/// <summary>How <see cref="IOrderService.CreateOrder(System.Guid,string,decimal,string,VibeCommerce.Module.Core.Models.Address,VibeCommerce.Module.Core.Models.Address,OrderStatus,OrderCreateOptions)"/> places an order; the defaults are an online order.</summary>
public sealed class OrderCreateOptions
{
    /// <summary>Shipping method name of goods handed over at the counter.</summary>
    public const string InStoreShippingMethod = "InStore";

    public static readonly OrderCreateOptions Online = new();

    public SalesChannel SalesChannel { get; init; } = SalesChannel.Online;

    /// <summary>
    /// Hold and take the stock only in this warehouse (a cash register's). The store-wide stock check is skipped then:
    /// the reservation in that warehouse is the check.
    /// </summary>
    public long? StockWarehouseId { get; init; }

    /// <summary>Tag the order with the customer's referring affiliate (online orders only).</summary>
    public bool AttachAffiliate { get; init; } = true;

    /// <summary>Handed over at the counter: no shipping method is looked up and the fee is 0.</summary>
    public bool InStoreShipping { get; init; }

    /// <summary>Service charge added to the total (restaurant bills at a cash register); 0 = none.</summary>
    public decimal ServiceChargeAmount { get; init; }

    /// <summary>Order note to keep instead of the checkout's (a restaurant bill: table and order type).</summary>
    public string OrderNote { get; init; }

    /// <summary>
    /// The caller runs the order inside its own transaction and publishes <c>AfterOrderCreated</c> (confirmation email)
    /// once that transaction commits, so nothing leaves for an order that is rolled back.
    /// </summary>
    public bool DeferAfterCreated { get; init; }
}
