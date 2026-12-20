using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Catalog.Models;

namespace VibeCommerce.Module.Pos.Models;

/// <summary>
/// Choices offered when a restaurant register adds an item ("Mức đường", "Topping"), for the products of its categories
/// and the products listed. <see cref="MinSelect"/> 1 = required; <see cref="MaxSelect"/> 0 = no limit.
/// </summary>
public class PosModifierGroup : EntityBase
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; }

    public int MinSelect { get; set; }

    public int MaxSelect { get; set; } = 1;

    public int DisplayOrder { get; set; }

    public IList<PosModifierOption> Options { get; set; } = [];

    public IList<PosModifierGroupCategory> Categories { get; set; } = [];

    public IList<PosModifierGroupProduct> Products { get; set; } = [];
}

/// <summary>
/// One choice. With <see cref="ProductId"/> it is an add-on sold at that product's price (and taken from its stock);
/// without, it is free and only printed for the kitchen ("Ít đá").
/// </summary>
public class PosModifierOption : EntityBase
{
    public long GroupId { get; set; }

    public PosModifierGroup Group { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; }

    public long? ProductId { get; set; }

    public Product Product { get; set; }

    public int DisplayOrder { get; set; }
}

public class PosModifierGroupCategory : EntityBase
{
    public long GroupId { get; set; }

    public PosModifierGroup Group { get; set; }

    public long CategoryId { get; set; }

    public Category Category { get; set; }
}

public class PosModifierGroupProduct : EntityBase
{
    public long GroupId { get; set; }

    public PosModifierGroup Group { get; set; }

    public long ProductId { get; set; }

    public Product Product { get; set; }
}
