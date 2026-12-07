using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Inventory.Models;

public enum StockCountStatus
{
    /// <summary>Quantities on hand were snapshotted; counted quantities are being entered.</summary>
    Counting = 10,

    /// <summary>Counting finished, waiting for approval.</summary>
    Pending = 20,

    /// <summary>Differences posted to the ledger as count adjustments.</summary>
    Completed = 30,

    Cancelled = 40
}

/// <summary>Physical count of a warehouse (kiểm kê). The difference between the counted quantity and the snapshot taken
/// when the count started is posted when it is approved, so sales made during the count are not lost.</summary>
public class StockCount : EntityBase
{
    [StringLength(50)]
    public string Number { get; set; }

    public long WarehouseId { get; set; }

    public Warehouse Warehouse { get; set; }

    public StockCountStatus Status { get; set; } = StockCountStatus.Counting;

    [StringLength(2000)]
    public string Note { get; set; }

    public long CreatedById { get; set; }

    public User CreatedBy { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public DateTimeOffset LatestUpdatedOn { get; set; }

    public long? CompletedById { get; set; }

    public User CompletedBy { get; set; }

    public DateTimeOffset? CompletedOn { get; set; }

    public IList<StockCountItem> Items { get; set; } = [];
}

public class StockCountItem : EntityBase
{
    public long StockCountId { get; set; }

    public StockCount StockCount { get; set; }

    public long ProductId { get; set; }

    public Product Product { get; set; }

    /// <summary>On hand when the count started.</summary>
    public int SystemQuantity { get; set; }

    /// <summary>Null until counted; uncounted lines are not adjusted.</summary>
    public int? CountedQuantity { get; set; }

    /// <summary>Average cost used for the adjustment (set when posted).</summary>
    public decimal UnitCost { get; set; }

    [StringLength(1000)]
    public string Note { get; set; }
}
