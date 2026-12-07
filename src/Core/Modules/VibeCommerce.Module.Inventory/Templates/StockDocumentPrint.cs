using System;
using System.Collections.Generic;

namespace VibeCommerce.Module.Inventory.Templates;

/// <summary>Data of a printed stock document (receipt, issue, transfer).</summary>
public class StockDocumentPrint
{
    public string Title { get; set; }

    public string Number { get; set; }

    public string Status { get; set; }

    public string Reason { get; set; }

    public DateTimeOffset DocumentDate { get; set; }

    public string WarehouseName { get; set; }

    public string ToWarehouseName { get; set; }

    public string SupplierName { get; set; }

    public string Reference { get; set; }

    public string Note { get; set; }

    public string CreatedBy { get; set; }

    public string ApprovedBy { get; set; }

    public bool ShowCost { get; set; }

    public decimal? TotalValue { get; set; }

    public IList<StockDocumentPrintItem> Items { get; set; } = [];
}

public record StockDocumentPrintItem(string ProductName, string Sku, int Quantity, decimal? UnitCost, decimal? Amount, string Note);
