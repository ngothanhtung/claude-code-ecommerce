using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Pos.Models;

/// <summary>A part of a restaurant register's floor ("Tầng 1", "Sân vườn") grouping its tables.</summary>
public class PosTableArea : EntityBase
{
    public long RegisterId { get; set; }

    public PosRegister Register { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; }

    public int DisplayOrder { get; set; }
}
