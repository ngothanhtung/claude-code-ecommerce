using System;
using System.Collections.Generic;

namespace VibeCommerce.Module.Vendors.FrontStore.Services;

/// <summary>Error codes of <see cref="IVendorPortalService"/> (Store API <c>code</c>; the portal shows <see cref="Message"/> translated).</summary>
public static class VendorPortalErrors
{
    /// <summary>The signed-in account is not an active user of an active vendor.</summary>
    public const string NotVendor = "vendor-only";

    public static string Message(string code) => code switch
    {
        NotVendor => "This page is for the users of an active seller.",
        _ => "Not found."
    };
}

/// <summary>A page of a list (1-based <see cref="Page"/>).</summary>
public sealed record PortalPage<T>(IList<T> Items, int Page, int PageSize, int Total)
{
    public int Pages => Total == 0 ? 1 : (Total + PageSize - 1) / PageSize;
}

/// <summary>The vendor the signed-in user works for.</summary>
public sealed record VendorProfile(long VendorId, string Name, string Email, string Description, string Slug, string UserFullName, string UserEmail);

/// <summary>Last 30 days of the vendor's orders and the state of its catalogue and stock.</summary>
public sealed record VendorDashboard(
    decimal Sales30Days,
    int Orders30Days,
    int OpenOrders,
    int Products,
    int PublishedProducts,
    int LowStock,
    int OpenShipments,
    IList<VendorOrderItem> RecentOrders);

public sealed record VendorOrderItem(long Id, long? ParentId, DateTimeOffset CreatedOn, int Status, string StatusName, string CustomerName, int Quantity, decimal OrderTotal);

public sealed record VendorOrderLine(long ProductId, string ProductName, string Sku, decimal UnitPrice, int Quantity, decimal TaxAmount, decimal DiscountAmount, decimal Total);

public sealed record VendorShipmentItem(long Id, long OrderId, string CarrierName, string TrackingNumber, int Status, string StatusKey, DateTimeOffset CreatedOn,
    DateTimeOffset? DeliveredOn, decimal CodAmount, string WarehouseName);

/// <summary>A vendor sub-order: what the vendor sells and where it goes.</summary>
public sealed class VendorOrderDetail
{
    public long Id { get; init; }

    /// <summary>The customer's order number (vendor orders are split from it).</summary>
    public long? ParentId { get; init; }

    public DateTimeOffset CreatedOn { get; init; }

    public int Status { get; init; }

    public string StatusName { get; init; }

    public string CustomerName { get; init; }

    public string ShippingName { get; init; }

    public string ShippingPhone { get; init; }

    public string ShippingAddress { get; init; }

    public string ShippingMethod { get; init; }

    public string PaymentMethod { get; init; }

    public string OrderNote { get; init; }

    public decimal SubTotal { get; init; }

    public decimal TaxAmount { get; init; }

    public decimal DiscountAmount { get; init; }

    public decimal ShippingFeeAmount { get; init; }

    public decimal OrderTotal { get; init; }

    public IList<VendorOrderLine> Items { get; init; } = [];

    public IList<VendorShipmentItem> Shipments { get; init; } = [];
}

public sealed record VendorProductItem(long Id, string Name, string Sku, string ThumbnailUrl, decimal Price, decimal? SpecialPrice, bool IsPublished,
    bool HasOptions, int StockQuantity, bool StockTrackingIsEnabled, string Slug);

public sealed record VendorStockItem(long ProductId, string ProductName, string Sku, long WarehouseId, string WarehouseName, int Quantity, int ReservedQuantity,
    int AvailableQuantity, int MinQuantity, bool IsLow);

public sealed record VendorWarehouse(long Id, string Name, string Code, bool IsActive);

/// <summary>List filters of the vendor portal (all optional).</summary>
public sealed class VendorListQuery
{
    /// <summary>Name / SKU (products, stock) or order number / customer name (orders).</summary>
    public string Search { get; set; }

    /// <summary>Orders: one <c>OrderStatus</c> value.</summary>
    public int? Status { get; set; }

    /// <summary>Stock: one of the vendor's warehouses.</summary>
    public long? WarehouseId { get; set; }

    /// <summary>Stock: only rows at or below their minimum.</summary>
    public bool LowOnly { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}
