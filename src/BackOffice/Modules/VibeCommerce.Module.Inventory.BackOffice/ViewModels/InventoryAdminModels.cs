using System;

namespace VibeCommerce.Module.Inventory.BackOffice.ViewModels;

public record StockGridItem(long Id, long ProductId, string ProductName, string ProductSku, int Quantity, int AdjustedQuantity);

public record StockHistoryItem(long Id, string Name, DateTimeOffset CreatedOn, string FullName, long AdjustedQuantity, string Note);

public record WarehouseOption(long Id, string Name);

public record WarehouseListItem(long Id, string Name, string VendorName);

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
