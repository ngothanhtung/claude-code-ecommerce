using System.Collections.Generic;
using System.Threading.Tasks;
using VibeCommerce.Module.Cms.Models;

namespace VibeCommerce.Module.Cms.Services;

/// <summary>Link to a CMS page or page category, name in the request language.</summary>
public record PageLink(long Id, string Name, string Slug);

/// <summary>A published page category as both storefront hosts show it.</summary>
public class StorePageCategory
{
    public long Id { get; set; }

    public string Name { get; set; }

    public string Slug { get; set; }

    public string Description { get; set; }

    public string MetaTitle { get; set; }

    public string MetaDescription { get; set; }

    /// <summary>Parent categories, root first (for the breadcrumb).</summary>
    public IList<PageLink> Parents { get; set; } = [];

    /// <summary>Published subcategories, by display order.</summary>
    public IList<PageLink> Children { get; set; } = [];

    /// <summary>Published pages of this category, by display order.</summary>
    public IList<PageLink> Pages { get; set; } = [];
}

/// <summary>Page categories: slugs (Core_Entity "PageCategory", routed at /{slug}) and the storefront reads.</summary>
public interface IPageCategoryService
{
    Task Create(PageCategory category);

    Task Update(PageCategory category);

    Task Delete(PageCategory category);

    /// <summary>The published category with its parents, subcategories and pages; null when missing or hidden.</summary>
    Task<StorePageCategory> GetPublished(long id);

    /// <summary>Breadcrumb of a page: its published category and that category's parents, root first (empty without one).</summary>
    Task<IList<PageLink>> GetTrail(long? categoryId);

    /// <summary>Published pages of a category, by display order (the "in this section" list next to a page).</summary>
    Task<IList<PageLink>> GetPublishedPages(long categoryId);
}
