using System;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Inventory.Models;

/// <summary>
/// One line of the stock ledger. Rows are only ever added: a mistake is corrected by a new row (a reversal), never by
/// editing or deleting one, so the ledger of a product in a warehouse always adds up to its <see cref="Stock"/>.
/// </summary>
public class StockMovement : EntityBase
{
    public DateTimeOffset CreatedOn { get; set; }

    public long WarehouseId { get; set; }

    public Warehouse Warehouse { get; set; }

    public long ProductId { get; set; }

    public Product Product { get; set; }

    public StockMovementType Type { get; set; }

    /// <summary>Cancels an earlier row of the same source (signs are the opposite of the original).</summary>
    public bool IsReversal { get; set; }

    /// <summary>Change of the quantity on hand (negative = out).</summary>
    public int Quantity { get; set; }

    /// <summary>Change of the reserved quantity.</summary>
    public int ReservedChange { get; set; }

    public int QuantityAfter { get; set; }

    public int ReservedAfter { get; set; }

    /// <summary>Cost of one unit moved (incoming: purchase cost; outgoing: the average cost at the time).</summary>
    public decimal UnitCost { get; set; }

    /// <summary>Signed stock value moved = <see cref="Quantity"/> × <see cref="UnitCost"/>.</summary>
    public decimal Value { get; set; }

    public decimal AverageCostAfter { get; set; }

    /// <summary>What caused the row: see <see cref="StockSources"/>.</summary>
    [StringLength(50)]
    public string SourceType { get; set; }

    public long? SourceId { get; set; }

    /// <summary>Number shown for the source (document number, order number…).</summary>
    [StringLength(100)]
    public string SourceNumber { get; set; }

    public long? OrderId { get; set; }

    public long? OrderItemId { get; set; }

    /// <summary>The combo sold when this row moves one of its components.</summary>
    public long? BundleProductId { get; set; }

    public long? CreatedById { get; set; }

    public User CreatedBy { get; set; }

    [StringLength(1000)]
    public string Note { get; set; }
}

public static class StockSources
{
    public const string System = "system";
    public const string Order = "order";
    public const string Shipment = "shipment";
    public const string ReturnRequest = "return-request";
    public const string Document = "stock-document";
    public const string Count = "stock-count";
    public const string Adjustment = "adjustment";
}
