using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace VibeCommerce.Module.Inventory.BackOffice.ViewModels;

/// <summary>A stock row of one warehouse. Costs are null without the inventory.cost permission.</summary>
public record StockGridItem(long Id, long ProductId, string ProductName, string ProductSku, bool IsVariant, int Quantity, int ReservedQuantity,
    int AvailableQuantity, int MinQuantity, decimal? AverageCost, decimal? StockValue);

public record WarehouseOption(long Id, string Name, bool IsActive);

public record WarehouseListItem(long Id, string Name, string Code, int Priority, bool IsActive, string VendorName, int ProductCount, int Quantity, int ReservedQuantity, decimal? StockValue);

/// <summary>Filter values of the warehouse grid (search.predicateObject).</summary>
public sealed class WarehouseGridSearch
{
    public string Name { get; set; }
}

/// <summary>Filter values of the warehouse product grid (search.predicateObject).</summary>
public sealed class WarehouseProductGridSearch
{
    public string ProductName { get; set; }

    public string ProductSku { get; set; }

    public bool? IsExistInWarehouse { get; set; }
}

/// <summary>Reorder level of a product in a warehouse.</summary>
public class StockMinForm
{
    public long ProductId { get; set; }

    [Range(0, int.MaxValue)]
    public int MinQuantity { get; set; }
}

/// <summary>Search object of POST api/stock-ledger/grid.</summary>
public sealed class StockLedgerFilter
{
    /// <summary>Product name or SKU, source number or note.</summary>
    public string Search { get; set; }

    public List<long> Warehouse { get; set; } = [];

    public long? ProductId { get; set; }

    /// <summary>StockMovementType values.</summary>
    public List<int> Type { get; set; } = [];

    /// <summary>Any of "in", "out", "adjust", "auto" (rows written from orders), "reserve" (reservations), "manual".</summary>
    public List<string> Group { get; set; } = [];

    /// <summary>Date range of the row (store-local days).</summary>
    public string Created { get; set; }

    public long? OrderId { get; set; }

    public string SourceType { get; set; }

    public long? SourceId { get; set; }

    public long? UserId { get; set; }
}

public record StockLedgerItem(long Id, DateTimeOffset CreatedOn, long WarehouseId, string WarehouseName, long ProductId, string ProductName, string Sku,
    int Type, bool IsReversal, int Quantity, int ReservedChange, int QuantityAfter, int ReservedAfter, decimal? UnitCost, decimal? Value,
    decimal? AverageCostAfter, string SourceType, long? SourceId, string SourceNumber, long? OrderId, string BundleName, string CreatedBy, string Note);

/// <summary>Stock card (thẻ kho) of a product in a warehouse over a period: balances and every row.</summary>
public class StockCard
{
    public long ProductId { get; set; }

    public string ProductName { get; set; }

    public string Sku { get; set; }

    public long WarehouseId { get; set; }

    public string WarehouseName { get; set; }

    public DateOnly From { get; set; }

    public DateOnly To { get; set; }

    public int OpeningQuantity { get; set; }

    public decimal? OpeningValue { get; set; }

    public int InQuantity { get; set; }

    public decimal? InValue { get; set; }

    public int OutQuantity { get; set; }

    public decimal? OutValue { get; set; }

    public int AdjustQuantity { get; set; }

    public decimal? AdjustValue { get; set; }

    public int ClosingQuantity { get; set; }

    public decimal? ClosingValue { get; set; }

    /// <summary>On hand, reserved and average cost now.</summary>
    public int Quantity { get; set; }

    public int ReservedQuantity { get; set; }

    public decimal? AverageCost { get; set; }

    public IList<StockLedgerItem> Rows { get; set; } = [];
}

/// <summary>Stock report filter (nhập – xuất – tồn).</summary>
public sealed class StockReportFilter
{
    /// <summary>"yyyy-MM-dd"; default: first day of this month.</summary>
    public string From { get; set; }

    /// <summary>"yyyy-MM-dd"; default: today.</summary>
    public string To { get; set; }

    public long? WarehouseId { get; set; }

    public string Search { get; set; }

    /// <summary>Hide products without balance or movement in the period.</summary>
    public bool HideEmpty { get; set; } = true;
}

public record StockReportRow(long ProductId, string ProductName, string Sku, int OpeningQuantity, decimal? OpeningValue, int InQuantity, decimal? InValue,
    int OutQuantity, decimal? OutValue, int AdjustQuantity, decimal? AdjustValue, int ClosingQuantity, decimal? ClosingValue);

public record WarehouseValue(long WarehouseId, string WarehouseName, int Quantity, int ReservedQuantity, decimal? Value);

public class StockReport
{
    public DateOnly From { get; set; }

    public DateOnly To { get; set; }

    public IList<StockReportRow> Rows { get; set; } = [];

    public StockReportRow Totals { get; set; }

    /// <summary>Cost of the goods sold in the period (sales minus customer returns, at cost).</summary>
    public decimal? CostOfGoodsSold { get; set; }

    public int SoldQuantity { get; set; }

    /// <summary>Stock now, per warehouse.</summary>
    public IList<WarehouseValue> Warehouses { get; set; } = [];

    public bool CanSeeCost { get; set; }
}

public class InventoryMonitorVm
{
    public DateTimeOffset CheckedOn { get; set; }

    public IList<VibeCommerce.Module.Inventory.Services.InventoryIssue> Issues { get; set; } = [];

    public IList<VibeCommerce.Module.Inventory.Services.LowStockItem> LowStock { get; set; } = [];
}

public class InventorySettingsForm
{
    public bool RequireSeparateApprover { get; set; }

    [EmailAddress]
    [StringLength(450)]
    public string AlertEmail { get; set; }
}
