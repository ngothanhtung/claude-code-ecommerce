using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Cms.BackOffice.ViewModels;
using VibeCommerce.Module.Cms.Models;
using VibeCommerce.Module.Cms.Services;
using VibeCommerce.Module.Core.BackOffice.Services;

namespace VibeCommerce.Module.Cms.BackOffice.Services;

/// <summary>CMS pages (HTML body sanitised) and their translations.</summary>
public interface IPageAdminService
{
    Task<IList<PageListItem>> GetPages();

    Task<PageForm> Get(long id);

    Task<Result<long>> Create(PageForm model);

    Task<Result> Update(long id, PageForm model);

    Task<Result> Delete(long id);

    Task<PageTranslationForm> GetTranslation(long id, string culture);

    Task<Result> SaveTranslation(long id, string culture, PageTranslationForm model);
}

public class PageAdminService(
    IRepository<Page> pageRepository,
    IRepository<PageCategory> categoryRepository,
    IRepository<PageGroup> groupRepository,
    IPageService pageService,
    IBackOfficeContext backOffice,
    ITranslationAdminService translations) : IPageAdminService
{
    private readonly IRepository<Page> _pageRepository = pageRepository;
    private readonly IRepository<PageCategory> _categoryRepository = categoryRepository;
    private readonly IRepository<PageGroup> _groupRepository = groupRepository;
    private readonly IPageService _pageService = pageService;
    private readonly IBackOfficeContext _backOffice = backOffice;
    private readonly ITranslationAdminService _translations = translations;

    public async Task<IList<PageListItem>> GetPages() =>
        await _pageRepository.Query()
            .Where(x => !x.IsDeleted)
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name)
            .Select(x => new PageListItem(
                x.Id, x.Name, x.Slug, x.CreatedOn, x.IsPublished,
                x.PageCategoryId, x.PageCategory.Name,
                x.PageGroupId, x.PageGroup.Name,
                x.DisplayOrder))
            .ToListAsync();

    public Task<PageForm> Get(long id) =>
        _pageRepository.Query().Where(x => x.Id == id).Select(x => new PageForm
        {
            Id = x.Id,
            Name = x.Name,
            Slug = x.Slug,
            MetaTitle = x.MetaTitle,
            MetaKeywords = x.MetaKeywords,
            MetaDescription = x.MetaDescription,
            Body = x.Body,
            IsPublished = x.IsPublished,
            PageCategoryId = x.PageCategoryId,
            PageGroupId = x.PageGroupId,
            DisplayOrder = x.DisplayOrder
        }).FirstOrDefaultAsync();

    public async Task<Result<long>> Create(PageForm model)
    {
        if (await CheckLinks(model) is { } error)
        {
            return Result.Fail<long>(error);
        }

        var currentUser = await _backOffice.GetUser();
        var page = new Page { CreatedBy = currentUser, LatestUpdatedBy = currentUser };
        Apply(model, page);
        await _pageService.Create(page);
        return Result.Ok(page.Id);
    }

    public async Task<Result> Update(long id, PageForm model)
    {
        var page = await _pageRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (page == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (await CheckLinks(model) is { } error)
        {
            return Result.Fail(error);
        }

        Apply(model, page);
        page.LatestUpdatedOn = DateTimeOffset.UtcNow;
        page.LatestUpdatedBy = await _backOffice.GetUser();
        await _pageService.Update(page);
        return Result.Ok();
    }

    public async Task<Result> Delete(long id)
    {
        var page = await _pageRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (page == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        await _pageService.Delete(page);
        return Result.Ok();
    }

    public async Task<PageTranslationForm> GetTranslation(long id, string culture)
    {
        var page = await _pageRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (page == null)
        {
            return null;
        }

        var translated = await _translations.Get(nameof(Page), id, culture);
        return new PageTranslationForm
        {
            DefaultCultureName = page.Name,
            Name = translated.Or(nameof(Page.Name), null),
            Body = translated.Or(nameof(Page.Body), null)
        };
    }

    public async Task<Result> SaveTranslation(long id, string culture, PageTranslationForm model)
    {
        if (!await _pageRepository.Query().AnyAsync(x => x.Id == id))
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        await _translations.Save(nameof(Page), id, culture, new Dictionary<string, string>
        {
            [nameof(Page.Name)] = model.Name,
            [nameof(Page.Body)] = HtmlContent.Sanitize(model.Body)
        });
        return Result.Ok();
    }

    private static void Apply(PageForm model, Page page)
    {
        page.Name = model.Name;
        page.Slug = model.Slug;
        page.MetaTitle = model.MetaTitle;
        page.MetaKeywords = model.MetaKeywords;
        page.MetaDescription = model.MetaDescription;
        page.Body = HtmlContent.Sanitize(model.Body);
        page.IsPublished = model.IsPublished;
        page.PageCategoryId = model.PageCategoryId > 0 ? model.PageCategoryId : null;
        page.PageGroupId = model.PageGroupId > 0 ? model.PageGroupId : null;
        page.DisplayOrder = model.DisplayOrder;
    }

    /// <summary>The picked category and group must exist.</summary>
    private async Task<string> CheckLinks(PageForm model)
    {
        if (model.PageCategoryId > 0 && !await _categoryRepository.Query().AnyAsync(x => x.Id == model.PageCategoryId))
        {
            return "Chuyên mục trang không tồn tại.";
        }

        if (model.PageGroupId > 0 && !await _groupRepository.Query().AnyAsync(x => x.Id == model.PageGroupId))
        {
            return "Nhóm trang không tồn tại.";
        }

        return null;
    }
}
