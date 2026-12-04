using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Core.Models;

/// <summary>
/// A back-office group of widgets (e.g. Sales, Products, Hero) to keep the widget list tidy. Admin-only: the
/// storefront ignores it. Deleting a group leaves its widgets without one.
/// </summary>
public class WidgetCategory : EntityBase
{
    [Required]
    [StringLength(450)]
    public string Name { get; set; }

    public string Description { get; set; }

    /// <summary>Order of the groups in lists and pickers (ascending, then name).</summary>
    public int DisplayOrder { get; set; }
}
