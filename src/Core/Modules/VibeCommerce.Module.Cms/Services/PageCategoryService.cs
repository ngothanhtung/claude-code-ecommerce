using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Cms.Models;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Cms.Services;

public class PageCategoryService(
    IRepository<PageCategory> categoryRepository,
    IRepository<Page> pageRepository,
    IEntityService entityService,
    IContentLocalizationService contentLocalization) : IPageCategoryService
{
    public const string PageCategoryEntityTypeId = "PageCategory";

    private readonly IRepository<PageCategory> _categoryRepository = categoryRepository;
    private readonly IRepository<Page> _pageRepository = pageRepository;
    private readonly IEntityService _entityService = entityService;
    private readonly IContentLocalizationService _contentLocalization = contentLocalization;

    public async Task Create(PageCategory category)
    {
        using var transaction = _categoryRepository.BeginTransaction();
        category.Slug = _entityService.ToSafeSlug(category.Slug, category.Id, PageCategoryEntityTypeId);
        _categoryRepository.Add(category);
        await _categoryRepository.SaveChangesAsync();

        _entityService.Add(category.Name, category.Slug, category.Id, PageCategoryEntityTypeId);
        await _categoryRepository.SaveChangesAsync();
        transaction.Commit();
    }

    public async Task Update(PageCategory category)
    {
        category.Slug = _entityService.ToSafeSlug(category.Slug, category.Id, PageCategoryEntityTypeId);
        _entityService.Update(category.Name, category.Slug, category.Id, PageCategoryEntityTypeId);
        await _categoryRepository.SaveChangesAsync();
    }

    public async Task Delete(PageCategory category)
    {
        _categoryRepository.Remove(category);
        await _entityService.Remove(category.Id, PageCategoryEntityTypeId);
        await _categoryRepository.SaveChangesAsync();
    }

    public async Task<StorePageCategory> GetPublished(long id)
    {
        var all = await LoadAll();
        if (!all.TryGetValue(id, out var category) || !IsVisible(category, all))
        {
            return null;
        }

        return new StorePageCategory
        {
            Id = category.Id,
            Name = Name(category),
            Slug = category.Slug,
            Description = _contentLocalization.GetLocalizedProperty(nameof(PageCategory), category.Id, nameof(PageCategory.Description), category.Description),
            MetaTitle = category.MetaTitle,
            MetaDescription = category.MetaDescription,
            Parents = category.ParentId is { } parentId ? Trail(parentId, all) : [],
            Children = [.. all.Values
                .Where(x => x.ParentId == id && x.IsPublished)
                .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name)
                .Select(x => new PageLink(x.Id, Name(x), x.Slug))],
            Pages = await GetPublishedPages(id)
        };
    }

    public async Task<IList<PageLink>> GetTrail(long? categoryId)
    {
        if (categoryId is not { } id)
        {
            return [];
        }

        var all = await LoadAll();
        return all.TryGetValue(id, out var category) && IsVisible(category, all) ? Trail(id, all) : [];
    }

    public async Task<IList<PageLink>> GetPublishedPages(long categoryId)
    {
        var pages = await _pageRepository.Query()
            .Where(x => x.PageCategoryId == categoryId && x.IsPublished && !x.IsDeleted)
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name)
            .Select(x => new { x.Id, x.Name, x.Slug })
            .ToListAsync();
        return [.. pages.Select(x => new PageLink(x.Id, _contentLocalization.GetLocalizedProperty(nameof(Page), x.Id, nameof(Page.Name), x.Name), x.Slug))];
    }

    // Stores have a handful of page categories: load them once and walk the tree in memory.
    private async Task<Dictionary<long, PageCategory>> LoadAll() =>
        await _categoryRepository.Query().AsNoTracking().ToDictionaryAsync(x => x.Id);

    /// <summary>Shown when it and every parent are published (a hidden parent hides its subtree).</summary>
    private static bool IsVisible(PageCategory category, Dictionary<long, PageCategory> all)
    {
        var seen = new HashSet<long>();
        for (var current = category; current != null; current = current.ParentId is { } p && all.TryGetValue(p, out var parent) ? parent : null)
        {
            if (!current.IsPublished || !seen.Add(current.Id))
            {
                return false;
            }
        }

        return true;
    }

    private List<PageLink> Trail(long id, Dictionary<long, PageCategory> all)
    {
        var trail = new List<PageLink>();
        var seen = new HashSet<long>();
        for (var current = all.GetValueOrDefault(id); current != null && seen.Add(current.Id); current = current.ParentId is { } p ? all.GetValueOrDefault(p) : null)
        {
            trail.Insert(0, new PageLink(current.Id, Name(current), current.Slug));
        }

        return trail;
    }

    private string Name(PageCategory category) =>
        _contentLocalization.GetLocalizedProperty(nameof(PageCategory), category.Id, nameof(PageCategory.Name), category.Name);
}
