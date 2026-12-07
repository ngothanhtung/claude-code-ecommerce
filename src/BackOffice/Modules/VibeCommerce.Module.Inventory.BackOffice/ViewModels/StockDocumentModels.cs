using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace VibeCommerce.Module.Inventory.BackOffice.ViewModels;

/// <summary>Search object of POST api/stock-documents/grid?type=.</summary>
public sealed class StockDocumentGridFilter
{
    /// <summary>Number, reference, note, supplier or product.</summary>
    public string Search { get; set; }

    /// <summary>StockDocumentStatus values.</summary>
    public List<int> Status { get; set; } = [];

    /// <summary>StockDocumentReason values.</summary>
    public List<int> Reason { get; set; } = [];

    public List<long> Warehouse { get; set; } = [];

    public List<long> Supplier { get; set; } = [];

    /// <summary>Document date range.</summary>
    public string Date { get; set; }
}

public record StockDocumentListItem(long Id, string Number, int Type, int Reason, int Status, DateTimeOffset DocumentDate, string WarehouseName,
    string ToWarehouseName, string SupplierName, string Reference, int ItemCount, int TotalQuantity, decimal? TotalValue, string CreatedBy, DateTimeOffset CreatedOn);

public class StockDocumentForm
{
    /// <summary>StockDocumentType (only read on create).</summary>
    public int Type { get; set; }

    /// <summary>StockDocumentReason.</summary>
    public int Reason { get; set; }

    public long WarehouseId { get; set; }

    public long? ToWarehouseId { get; set; }

    public long? SupplierId { get; set; }

    /// <summary>Date of the document ("yyyy-MM-dd" or an instant); default now.</summary>
    public DateTimeOffset? DocumentDate { get; set; }

    [StringLength(100)]
    public string Reference { get; set; }

    [StringLength(2000)]
    public string Note { get; set; }

    public IList<StockDocumentItemForm> Items { get; set; } = [];
}

public class StockDocumentItemForm
{
    public long ProductId { get; set; }

    public int Quantity { get; set; }

    /// <summary>Purchase cost of one unit (receipts only).</summary>
    public decimal UnitCost { get; set; }

    [StringLength(1000)]
    public string Note { get; set; }
}

public record StockDocumentItemVm(long Id, long ProductId, string ProductName, string Sku, int Quantity, decimal? UnitCost, decimal? Amount,
    int AvailableQuantity, decimal? AverageCost, string Note);

public class StockDocumentDetail
{
    public long Id { get; set; }

    public string Number { get; set; }

    public int Type { get; set; }

    public int Reason { get; set; }

    public int Status { get; set; }

    public long WarehouseId { get; set; }

    public string WarehouseName { get; set; }

    public long? ToWarehouseId { get; set; }

    public string ToWarehouseName { get; set; }

    public long? SupplierId { get; set; }

    public string SupplierName { get; set; }

    public DateTimeOffset DocumentDate { get; set; }

    public string Reference { get; set; }

    public string Note { get; set; }

    public string CreatedBy { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public string ApprovedBy { get; set; }

    public DateTimeOffset? ApprovedOn { get; set; }

    public string ReceivedBy { get; set; }

    public DateTimeOffset? ReceivedOn { get; set; }

    public string CancelledBy { get; set; }

    public DateTimeOffset? CancelledOn { get; set; }

    public string CancelReason { get; set; }

    public IList<StockDocumentItemVm> Items { get; set; } = [];

    public int TotalQuantity { get; set; }

    public decimal? TotalValue { get; set; }

    public bool CanEdit { get; set; }

    public bool CanSubmit { get; set; }

    public bool CanApprove { get; set; }

    /// <summary>Why the current user cannot approve (separate approver rule…), shown next to the button.</summary>
    public string ApproveBlockedReason { get; set; }

    public bool CanReceive { get; set; }

    public bool CanCancel { get; set; }

    public bool CanSeeCost { get; set; }
}

public class CancelForm
{
    [StringLength(1000)]
    public string Reason { get; set; }
}

/// <summary>Search object of POST api/stock-counts/grid.</summary>
public sealed class StockCountGridFilter
{
    public string Search { get; set; }

    public List<int> Status { get; set; } = [];

    public List<long> Warehouse { get; set; } = [];

    public string Created { get; set; }
}

public record StockCountListItem(long Id, string Number, string WarehouseName, int Status, int ItemCount, int CountedCount, int ShortQuantity, int OverQuantity,
    string CreatedBy, DateTimeOffset CreatedOn, DateTimeOffset? CompletedOn);

public class StockCountCreateForm
{
    public long WarehouseId { get; set; }

    [StringLength(2000)]
    public string Note { get; set; }

    /// <summary>Products to count; empty = every product stocked in the warehouse.</summary>
    public List<long> ProductIds { get; set; } = [];
}

public record StockCountItemVm(long Id, long ProductId, string ProductName, string Sku, int SystemQuantity, int? CountedQuantity, int? Difference,
    int CurrentQuantity, decimal? UnitCost, decimal? DifferenceValue, string Note);

public class StockCountDetail
{
    public long Id { get; set; }

    public string Number { get; set; }

    public long WarehouseId { get; set; }

    public string WarehouseName { get; set; }

    public int Status { get; set; }

    public string Note { get; set; }

    public string CreatedBy { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public string CompletedBy { get; set; }

    public DateTimeOffset? CompletedOn { get; set; }

    public IList<StockCountItemVm> Items { get; set; } = [];

    public bool CanEdit { get; set; }

    public bool CanApprove { get; set; }

    public string ApproveBlockedReason { get; set; }

    public bool CanSeeCost { get; set; }
}

public class StockCountSaveForm
{
    [StringLength(2000)]
    public string Note { get; set; }

    public IList<StockCountLineForm> Items { get; set; } = [];

    /// <summary>Send for approval after saving.</summary>
    public bool Submit { get; set; }
}

public class StockCountLineForm
{
    public long Id { get; set; }

    public int? CountedQuantity { get; set; }

    [StringLength(1000)]
    public string Note { get; set; }
}

/// <summary>Search object of POST api/suppliers/grid.</summary>
public sealed class SupplierGridFilter
{
    public string Search { get; set; }

    public List<string> Status { get; set; } = [];
}

public record SupplierListItem(long Id, string Code, string Name, string TaxCode, string ContactName, string Phone, string Email, bool IsActive, int ReceiptCount);

public record SupplierOption(long Id, string Name, string Code);

public class SupplierForm
{
    [StringLength(50)]
    public string Code { get; set; }

    [Required]
    [StringLength(450)]
    public string Name { get; set; }

    [StringLength(50)]
    public string TaxCode { get; set; }

    [StringLength(450)]
    public string ContactName { get; set; }

    [StringLength(50)]
    public string Phone { get; set; }

    [EmailAddress]
    [StringLength(450)]
    public string Email { get; set; }

    [StringLength(1000)]
    public string Address { get; set; }

    [StringLength(2000)]
    public string Note { get; set; }

    public bool IsActive { get; set; } = true;
}

public record ProductComponentItem(long ComponentId, string Name, string Sku, int Quantity, int StockQuantity, bool StockTrackingIsEnabled);

public class ProductComponentsVm
{
    /// <summary>Why the product cannot be a combo (has variants, has its own stock…); null when it can.</summary>
    public string Blocked { get; set; }

    /// <summary>Combos that can be sold now (from the scarcest component).</summary>
    public int AvailableQuantity { get; set; }

    public IList<ProductComponentItem> Items { get; set; } = [];
}

public class ProductComponentsForm
{
    public IList<ProductComponentLine> Items { get; set; } = [];
}

public record ProductComponentLine(long ComponentId, int Quantity);

/// <summary>Stock of a product per warehouse (product detail).</summary>
public record ProductStockRow(long WarehouseId, string WarehouseName, bool IsActive, int Quantity, int ReservedQuantity, int AvailableQuantity, int MinQuantity, decimal? AverageCost);
