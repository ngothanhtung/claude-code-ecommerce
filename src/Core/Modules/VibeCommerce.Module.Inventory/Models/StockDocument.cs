using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Inventory.Models;

public enum StockDocumentType
{
    /// <summary>Goods receipt (phiếu nhập kho).</summary>
    Receipt = 1,

    /// <summary>Goods issue other than sales (phiếu xuất kho).</summary>
    Issue = 2,

    /// <summary>Transfer between two warehouses (phiếu chuyển kho).</summary>
    Transfer = 3
}

public enum StockDocumentReason
{
    Purchase = 10,
    OtherReceipt = 19,

    Damaged = 20,
    Expired = 21,
    InternalUse = 22,
    ReturnToSupplier = 23,
    Gift = 24,
    OtherIssue = 29,

    Transfer = 30
}

public enum StockDocumentStatus
{
    /// <summary>Being prepared; can be edited or deleted.</summary>
    Draft = 10,

    /// <summary>Sent for approval; locked.</summary>
    Pending = 20,

    /// <summary>Transfer approved: goods left the source warehouse and wait to be received.</summary>
    InTransit = 25,

    /// <summary>Posted to the stock ledger.</summary>
    Completed = 30,

    /// <summary>Canceled; a posted document is canceled by reversal rows in the ledger.</summary>
    Cancelled = 40
}

/// <summary>A receipt, issue or transfer. Stock only changes when it is approved (posted); posted documents are
/// never edited, only canceled by reversal.</summary>
public class StockDocument : EntityBase
{
    [StringLength(50)]
    public string Number { get; set; }

    public StockDocumentType Type { get; set; }

    public StockDocumentReason Reason { get; set; }

    public StockDocumentStatus Status { get; set; } = StockDocumentStatus.Draft;

    public long WarehouseId { get; set; }

    public Warehouse Warehouse { get; set; }

    /// <summary>Destination of a transfer.</summary>
    public long? ToWarehouseId { get; set; }

    public Warehouse ToWarehouse { get; set; }

    public long? SupplierId { get; set; }

    public Supplier Supplier { get; set; }

    public DateTimeOffset DocumentDate { get; set; }

    /// <summary>Outside reference, e.g. the supplier's invoice number.</summary>
    [StringLength(100)]
    public string Reference { get; set; }

    [StringLength(2000)]
    public string Note { get; set; }

    public long CreatedById { get; set; }

    public User CreatedBy { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public DateTimeOffset LatestUpdatedOn { get; set; }

    public long? ApprovedById { get; set; }

    public User ApprovedBy { get; set; }

    public DateTimeOffset? ApprovedOn { get; set; }

    public long? ReceivedById { get; set; }

    public User ReceivedBy { get; set; }

    public DateTimeOffset? ReceivedOn { get; set; }

    public long? CancelledById { get; set; }

    public User CancelledBy { get; set; }

    public DateTimeOffset? CancelledOn { get; set; }

    [StringLength(1000)]
    public string CancelReason { get; set; }

    public IList<StockDocumentItem> Items { get; set; } = [];
}

public class StockDocumentItem : EntityBase
{
    public long StockDocumentId { get; set; }

    public StockDocument StockDocument { get; set; }

    public long ProductId { get; set; }

    public Product Product { get; set; }

    public int Quantity { get; set; }

    /// <summary>Receipts: the purchase cost entered. Issues and transfers: the average cost when posted.</summary>
    public decimal UnitCost { get; set; }

    [StringLength(1000)]
    public string Note { get; set; }
}
