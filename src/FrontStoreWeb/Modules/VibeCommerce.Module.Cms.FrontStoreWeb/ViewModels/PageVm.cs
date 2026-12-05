using System.Collections.Generic;
using VibeCommerce.Module.Cms.Services;

namespace VibeCommerce.Module.Cms.FrontStoreWeb.ViewModels;

public class PageVm
{
    public long Id { get; set; }

    public string Name { get; set; }

    public string Body { get; set; }

    public string MetaTitle { get; set; }

    public string MetaKeywords { get; set; }

    public string MetaDescription { get; set; }

    /// <summary>The page's category and its parents, root first (empty without a category).</summary>
    public IList<PageLink> Trail { get; set; } = [];

    /// <summary>Published pages of the same category ("in this section"), including this one.</summary>
    public IList<PageLink> SectionPages { get; set; } = [];
}
