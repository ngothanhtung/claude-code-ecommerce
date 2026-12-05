using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Cms.Models;

/// <summary>
/// Storefront folder of CMS pages (e.g. Policies > Returns), a tree with its own slug: /{slug} lists its published
/// pages and subcategories.
/// </summary>
public class PageCategory : EntityBase
{
    [Required(ErrorMessage = "The {0} field is required.")]
    [StringLength(450)]
    public string Name { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    [StringLength(450)]
    public string Slug { get; set; }

    public string Description { get; set; }

    public long? ParentId { get; set; }

    public PageCategory Parent { get; set; }

    public IList<PageCategory> Children { get; protected set; } = [];

    public int DisplayOrder { get; set; }

    public bool IsPublished { get; set; }

    [StringLength(450)]
    public string MetaTitle { get; set; }

    public string MetaDescription { get; set; }
}
