namespace VibeCommerce.Module.Shipments.Services;

public class ShipmentItemVm
{
    public long ProductId { get; set; }

    public string ProductName { get; set; }

    public string ProductSku { get; set; }

    public long OrderItemId { get; set; }

    public int OrderedQuantity { get; set; }

    public int ShippedQuantity { get; set; }

    /// <summary>Units that can leave the chosen warehouse (stock not held for other orders plus what is held for this one).</summary>
    public int AvailableQuantity { get; set; }

    /// <summary>False when the product's stock is not tracked (no limit).</summary>
    public bool IsStockTracked { get; set; } = true;

    public int QuantityToShip { get; set; }
}
