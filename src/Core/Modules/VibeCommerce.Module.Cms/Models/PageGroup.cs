using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Cms.Models;

/// <summary>Back-office folder for CMS pages (e.g. Legal, Landing pages); the storefront ignores it.</summary>
public class PageGroup : EntityBase
{
    [Required(ErrorMessage = "The {0} field is required.")]
    [StringLength(450)]
    public string Name { get; set; }

    public string Description { get; set; }

    public int DisplayOrder { get; set; }
}
