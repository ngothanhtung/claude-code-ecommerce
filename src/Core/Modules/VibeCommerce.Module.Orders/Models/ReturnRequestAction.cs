using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Orders.Models;

/// <summary>A choice of the return form's "Requested action" list (translated name).</summary>
public class ReturnRequestAction : EntityBase
{
    [Required]
    [StringLength(450)]
    public string Name { get; set; }

    public int DisplayOrder { get; set; }
}
