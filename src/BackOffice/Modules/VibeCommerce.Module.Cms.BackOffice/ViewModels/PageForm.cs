using System.ComponentModel.DataAnnotations;
using VibeCommerce.Module.Cms.ViewModels;

namespace VibeCommerce.Module.Cms.BackOffice.ViewModels;

public class PageForm
{
    public PageForm()
    {
        IsPublished = true;
    }

    public long Id { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    public string Name { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    public string Slug { get; set; }

    public string MetaTitle { get; set; }

    public string MetaKeywords { get; set; }

    public string MetaDescription { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    public string Body { get; set; }

    public bool IsPublished { get; set; }

    /// <summary>Storefront category (null = none).</summary>
    public long? PageCategoryId { get; set; }

    /// <summary>Back-office group (null = none).</summary>
    public long? PageGroupId { get; set; }

    public int DisplayOrder { get; set; }
}
