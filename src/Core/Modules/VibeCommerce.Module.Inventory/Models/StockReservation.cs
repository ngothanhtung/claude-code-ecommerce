using System;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Catalog.Models;

namespace VibeCommerce.Module.Inventory.Models;

/// <summary>
/// Stock of one order line in one warehouse: what is still held (<see cref="Quantity"/>), what already left
/// (<see cref="IssuedQuantity"/>) and what came back (<see cref="ReturnedQuantity"/>). A combo line has one row per
/// component. The order foreign keys are configured by the Orders module.
/// </summary>
public class StockReservation : EntityBase
{
    public long OrderId { get; set; }

    public long OrderItemId { get; set; }

    /// <summary>The product taken from stock (the line's product, or a component of a combo).</summary>
    public long ProductId { get; set; }

    public Product Product { get; set; }

    /// <summary>The combo of the order line when <see cref="ProductId"/> is one of its components.</summary>
    public long? BundleProductId { get; set; }

    /// <summary>Units of <see cref="ProductId"/> in one unit of the order line.</summary>
    public int UnitsPerItem { get; set; } = 1;

    public long WarehouseId { get; set; }

    public Warehouse Warehouse { get; set; }

    public int Quantity { get; set; }

    public int IssuedQuantity { get; set; }

    public int ReturnedQuantity { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public DateTimeOffset LatestUpdatedOn { get; set; }
}
