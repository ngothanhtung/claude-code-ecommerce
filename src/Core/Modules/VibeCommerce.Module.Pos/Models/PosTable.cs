using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Pos.Models;

/// <summary>
/// A table of a restaurant register. At most one open dine-in tab per table. A table that had tabs is never deleted, only
/// hidden (<see cref="IsActive"/> = false), so old tabs keep their table name.
/// </summary>
public class PosTable : EntityBase
{
    public long RegisterId { get; set; }

    public PosRegister Register { get; set; }

    public long? AreaId { get; set; }

    public PosTableArea Area { get; set; }

    /// <summary>Shown on the floor plan, tickets and receipts ("B7"); unique per register, ignoring case.</summary>
    [Required]
    [StringLength(50)]
    public string Name { get; set; }

    public int Seats { get; set; }

    public int DisplayOrder { get; set; }

    public bool IsActive { get; set; } = true;
}
