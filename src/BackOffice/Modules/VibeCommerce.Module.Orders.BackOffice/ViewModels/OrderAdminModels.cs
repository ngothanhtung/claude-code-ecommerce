using System;
using System.Collections.Generic;
using VibeCommerce.Module.Checkouts.ViewModels;

namespace VibeCommerce.Module.Orders.BackOffice.ViewModels;

public record RecentOrder(long Id, string CustomerName, decimal OrderTotal, string OrderTotalString, string OrderStatus, DateTimeOffset CreatedOn);

/// <summary>Row of the order list (Medusa-style payment and fulfillment columns).</summary>
public record OrderGridItem
{
    public long Id { get; init; }
    public string CustomerName { get; init; }
    public string CustomerEmail { get; init; }
    public decimal OrderTotal { get; init; }
    public string OrderTotalString { get; init; }
    public string OrderStatus { get; init; }
    public string PaymentMethod { get; init; }
    public decimal PaidAmount { get; init; }
    public int OrderedQuantity { get; init; }
    public int ShippedQuantity { get; init; }
    public string ShipTo { get; init; }

    /// <summary>Sold at a cash register (sales channel POS).</summary>
    public bool IsPos { get; init; }
    public DateTimeOffset CreatedOn { get; init; }
}

public record OrderStatusOption(int Id, string Name);

public record OrderHistoryItem(string OldStatus, string NewStatus, long CreatedById, string CreatedByFullName, string Note, DateTimeOffset CreatedOn);

public sealed record SalesDay(string Date, decimal Fulfilled, decimal Open, int Orders);

public sealed record Kpi(decimal Current, decimal Previous);

/// <summary>Sales figures of the dashboard: daily revenue, period KPIs and order counts by status.</summary>
public sealed record SalesReport(
    string Today,
    int PeriodDays,
    IList<SalesDay> Days,
    Kpi Revenue,
    Kpi Orders,
    Kpi Customers,
    Kpi AverageOrder,
    IDictionary<string, int> StatusCounts);

/// <summary>An order started by an admin on behalf of a customer.</summary>
public class AdminCheckoutRequest
{
    public long CustomerId { get; set; }

    public string CouponCode { get; set; }

    public IList<CartItemToCheckoutVm> Items { get; set; } = [];
}

public record CustomerAddresses(IList<ShippingAddressVm> Addresses, long? DefaultShippingAddressId);
