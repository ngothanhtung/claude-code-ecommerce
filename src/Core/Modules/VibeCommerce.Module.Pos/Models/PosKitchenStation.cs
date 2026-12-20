using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Pos.Models;

/// <summary>
/// Where items are prepared ("Bếp", "Quầy nước"); each has its own ticket printer, set on each register device. An item
/// goes to the first station (by <see cref="DisplayOrder"/>) holding one of its categories, else to the first station.
/// </summary>
public class PosKitchenStation : EntityBase
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; }

    public int DisplayOrder { get; set; }

    public IList<PosKitchenStationCategory> Categories { get; set; } = [];
}

public class PosKitchenStationCategory : EntityBase
{
    public long StationId { get; set; }

    public PosKitchenStation Station { get; set; }

    public long CategoryId { get; set; }

    public Catalog.Models.Category Category { get; set; }
}
