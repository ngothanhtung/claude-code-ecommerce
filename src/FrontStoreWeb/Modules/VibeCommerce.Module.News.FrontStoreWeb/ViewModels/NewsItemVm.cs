using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace VibeCommerce.Module.News.FrontStoreWeb.ViewModels;

public class NewsItemVm
{
    public NewsItemVm()
    {
        IsPublished = true;
    }

    public long Id { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    public string Name { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    public string Slug { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    public string ShortContent { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    public string FullContent { get; set; }

    public bool IsPublished { get; set; }

    public string ThumbnailImageUrl { get; set; }

    public IList<long> NewsCategoryIds { get; set; } = [];

    public System.DateTimeOffset PublishedOn { get; set; }

    public string MetaTitle { get; set; }

    public string MetaDescription { get; set; }

    /// <summary>Published categories of the item (chips under the title).</summary>
    public IList<NewsCategoryVm> Categories { get; set; } = [];
}
