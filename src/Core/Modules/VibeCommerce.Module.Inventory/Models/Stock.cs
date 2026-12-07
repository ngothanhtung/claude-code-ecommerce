using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Catalog.Models;

namespace VibeCommerce.Module.Inventory.Models;

/// <summary>
/// One product in one warehouse. <see cref="Quantity"/> is on hand, <see cref="ReservedQuantity"/> is held for
/// orders not shipped yet; what can be sold is the difference. Only <c>IInventoryService</c> changes them, always
/// with a <see cref="StockMovement"/> row, so the ledger explains every unit.
/// </summary>
public class Stock : EntityBase
{
    public long ProductId { get; set; }

    public Product Product { get; set; }

    public long WarehouseId { get; set; }

    public Warehouse Warehouse { get; set; }

    /// <summary>Units on hand (never negative).</summary>
    [ConcurrencyCheck]
    public int Quantity { get; set; }

    /// <summary>Units held for orders until they are shipped or canceled.</summary>
    [ConcurrencyCheck]
    public int ReservedQuantity { get; set; }

    /// <summary>Moving weighted average cost of one unit on hand.</summary>
    public decimal AverageCost { get; set; }

    /// <summary>Reorder level: a low-stock alert is raised when the available quantity falls to it (0 = no alert).</summary>
    public int MinQuantity { get; set; }

    public int AvailableQuantity => Quantity - ReservedQuantity;
}
