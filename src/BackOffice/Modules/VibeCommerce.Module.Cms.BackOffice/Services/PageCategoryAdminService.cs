using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Cms.BackOffice.ViewModels;
using VibeCommerce.Module.Cms.Models;
using VibeCommerce.Module.Cms.Services;

namespace VibeCommerce.Module.Cms.BackOffice.Services;

/// <summary>
/// Page categories (storefront tree with slugs, translated name/description through content translations) and page
/// groups (back-office folders).
/// </summary>
public interface IPageCategoryAdminService
{
    /// <summary>Categories in tree order (parents before their children, then display order and name).</summary>
    Task<IList<PageCategoryListItem>> GetCategories();

    Task<PageCategoryForm> GetCategory(long id);

    Task<Result<long>> CreateCategory(PageCategoryForm model);

    Task<Result> UpdateCategory(long id, PageCategoryForm model);

    /// <summary>Fails while it has subcategories; its pages keep living without a category.</summary>
    Task<Result> DeleteCategory(long id);

    Task<IList<PageGroupListItem>> GetGroups();

    Task<PageGroupForm> GetGroup(long id);

    Task<long> CreateGroup(PageGroupForm model);

    Task<Result> UpdateGroup(long id, PageGroupForm model);

    /// <summary>Its pages keep living without a group.</summary>
    Task<Result> DeleteGroup(long id);
}

public class PageCategoryAdminService(
    IRepository<PageCategory> categoryRepository,
    IRepository<PageGroup> groupRepository,
    IRepository<Page> pageRepository,
    IPageCategoryService categoryService) : IPageCategoryAdminService
{
    private readonly IRepository<PageCategory> _categoryRepository = categoryRepository;
    private readonly IRepository<PageGroup> _groupRepository = groupRepository;
    private readonly IRepository<Page> _pageRepository = pageRepository;
    private readonly IPageCategoryService _categoryService = categoryService;

    public async Task<IList<PageCategoryListItem>> GetCategories()
    {
        var categories = await _categoryRepository.Query().AsNoTracking().ToListAsync();
        var counts = await _pageRepository.Query()
            .Where(x => !x.IsDeleted && x.PageCategoryId != null)
            .GroupBy(x => x.PageCategoryId.Value)
            .Select(g => new { Id = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.Count);

        var children = categories.ToLookup(x => x.ParentId);
        var known = categories.Select(x => x.Id).ToHashSet();
        var result = new List<PageCategoryListItem>();
        var seen = new HashSet<long>();

        void Walk(PageCategory category, string parentPath, int depth)
        {
            if (!seen.Add(category.Id))
            {
                return;
            }

            var path = parentPath == null ? category.Name : $"{parentPath} > {category.Name}";
            result.Add(new PageCategoryListItem(category.Id, category.Name, path, depth, category.Slug, category.ParentId,
                category.DisplayOrder, category.IsPublished, counts.GetValueOrDefault(category.Id)));
            foreach (var child in Ordered(children[category.Id]))
            {
                Walk(child, path, depth + 1);
            }
        }

        // Roots, plus orphans whose parent is gone, so nothing disappears from the list.
        foreach (var root in Ordered(categories.Where(x => x.ParentId == null || !known.Contains(x.ParentId.Value))))
        {
            Walk(root, null, 0);
        }

        return result;
    }

    public Task<PageCategoryForm> GetCategory(long id) =>
        _categoryRepository.Query().Where(x => x.Id == id).Select(x => new PageCategoryForm
        {
            Id = x.Id,
            Name = x.Name,
            Slug = x.Slug,
            Description = x.Description,
            ParentId = x.ParentId,
            DisplayOrder = x.DisplayOrder,
            IsPublished = x.IsPublished,
            MetaTitle = x.MetaTitle,
            MetaDescription = x.MetaDescription
        }).FirstOrDefaultAsync();

    public async Task<Result<long>> CreateCategory(PageCategoryForm model)
    {
        if (await CheckParent(0, model.ParentId) is { } error)
        {
            return Result.Fail<long>(error);
        }

        var category = new PageCategory();
        Apply(model, category);
        await _categoryService.Create(category);
        return Result.Ok(category.Id);
    }

    public async Task<Result> UpdateCategory(long id, PageCategoryForm model)
    {
        var category = await _categoryRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (category == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (await CheckParent(id, model.ParentId) is { } error)
        {
            return Result.Fail(error);
        }

        Apply(model, category);
        await _categoryService.Update(category);
        return Result.Ok();
    }

    public async Task<Result> DeleteCategory(long id)
    {
        var category = await _categoryRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (category == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (await _categoryRepository.Query().AnyAsync(x => x.ParentId == id))
        {
            return Result.Fail("Chuyên mục còn chuyên mục con: hãy chuyển hoặc xoá các chuyên mục con trước.");
        }

        await _categoryService.Delete(category);
        return Result.Ok();
    }

    public async Task<IList<PageGroupListItem>> GetGroups() =>
        await _groupRepository.Query()
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name)
            .Select(x => new PageGroupListItem(x.Id, x.Name, x.Description, x.DisplayOrder,
                _pageRepository.Query().Count(p => p.PageGroupId == x.Id && !p.IsDeleted)))
            .ToListAsync();

    public Task<PageGroupForm> GetGroup(long id) =>
        _groupRepository.Query().Where(x => x.Id == id)
            .Select(x => new PageGroupForm { Id = x.Id, Name = x.Name, Description = x.Description, DisplayOrder = x.DisplayOrder })
            .FirstOrDefaultAsync();

    public async Task<long> CreateGroup(PageGroupForm model)
    {
        var group = new PageGroup();
        Apply(model, group);
        _groupRepository.Add(group);
        await _groupRepository.SaveChangesAsync();
        return group.Id;
    }

    public async Task<Result> UpdateGroup(long id, PageGroupForm model)
    {
        var group = await _groupRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (group == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        Apply(model, group);
        await _groupRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> DeleteGroup(long id)
    {
        var group = await _groupRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (group == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        _groupRepository.Remove(group);
        await _groupRepository.SaveChangesAsync();
        return Result.Ok();
    }

    private static IEnumerable<PageCategory> Ordered(IEnumerable<PageCategory> categories) =>
        categories.OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name);

    /// <summary>The parent must exist and must not be the category itself or one of its subcategories.</summary>
    private async Task<string> CheckParent(long id, long? parentId)
    {
        if (parentId is not > 0)
        {
            return null;
        }

        var parents = await _categoryRepository.Query().AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.ParentId);
        if (!parents.ContainsKey(parentId.Value))
        {
            return "Chuyên mục cha không tồn tại.";
        }

        var seen = new HashSet<long>();
        for (long? current = parentId; current is { } c && seen.Add(c); current = parents.GetValueOrDefault(c))
        {
            if (c == id)
            {
                return "Không thể đặt chuyên mục vào chính nó hoặc vào chuyên mục con của nó.";
            }
        }

        return null;
    }

    private static void Apply(PageCategoryForm model, PageCategory category)
    {
        category.Name = model.Name.Trim();
        category.Slug = model.Slug;
        category.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        category.ParentId = model.ParentId > 0 ? model.ParentId : null;
        category.DisplayOrder = model.DisplayOrder;
        category.IsPublished = model.IsPublished;
        category.MetaTitle = model.MetaTitle;
        category.MetaDescription = model.MetaDescription;
    }

    private static void Apply(PageGroupForm model, PageGroup group)
    {
        group.Name = model.Name.Trim();
        group.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        group.DisplayOrder = model.DisplayOrder;
    }
}
