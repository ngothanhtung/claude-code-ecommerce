namespace VibeCommerce.Module.Inventory.Models;

/// <summary>Kinds of stock ledger rows. Receipts, issues and transfers come from stock documents; sales, reservations and
/// customer returns are written automatically from orders, shipments and return requests.</summary>
public enum StockMovementType
{
    /// <summary>Opening balance when the ledger started.</summary>
    Opening = 1,

    Receipt = 10,

    Issue = 20,

    TransferOut = 30,

    TransferIn = 31,

    /// <summary>Goods leaving for an order: by a shipment, or automatically when the order is marked shipped/complete.</summary>
    Sale = 40,

    /// <summary>Units of a shipment that never reached the customer (cancelled before pickup, returned by the carrier), back at the cost they left with and held for the order again.</summary>
    ShipmentReturn = 45,

    CustomerReturn = 50,

    CountAdjustment = 60,

    Adjustment = 70,

    /// <summary>Units held for an order (on hand unchanged).</summary>
    Reserve = 80,

    /// <summary>Units no longer held for an order (canceled, or shipped from another warehouse).</summary>
    Release = 81
}

public static class StockMovementTypes
{
    /// <summary>Types counted as "in" by the stock report.</summary>
    public static readonly StockMovementType[] In = [StockMovementType.Receipt, StockMovementType.TransferIn, StockMovementType.CustomerReturn, StockMovementType.ShipmentReturn];

    /// <summary>Types counted as "out" by the stock report.</summary>
    public static readonly StockMovementType[] Out = [StockMovementType.Issue, StockMovementType.TransferOut, StockMovementType.Sale];

    /// <summary>Corrections: counts and manual adjustments.</summary>
    public static readonly StockMovementType[] Adjustments = [StockMovementType.CountAdjustment, StockMovementType.Adjustment];

    /// <summary>Rows written by the system from orders (the automatic deduction log).</summary>
    public static readonly StockMovementType[] Automatic = [StockMovementType.Reserve, StockMovementType.Release, StockMovementType.Sale, StockMovementType.ShipmentReturn, StockMovementType.CustomerReturn];
}
