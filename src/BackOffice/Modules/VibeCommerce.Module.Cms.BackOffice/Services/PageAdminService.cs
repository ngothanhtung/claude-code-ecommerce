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

    Task<long> Create(PageForm model);

    Task<Result> Update(long id, PageForm model);

    Task<Result> Delete(long id);

    Task<PageTranslationForm> GetTranslation(long id, string culture);

    Task<Result> SaveTranslation(long id, string culture, PageTranslationForm model);
}

public class PageAdminService(
    IRepository<Page> pageRepository,
    IPageService pageService,
    IBackOfficeContext backOffice,
    ITranslationAdminService translations) : IPageAdminService
{
    private readonly IRepository<Page> _pageRepository = pageRepository;
    private readonly IPageService _pageService = pageService;
    private readonly IBackOfficeContext _backOffice = backOffice;
    private readonly ITranslationAdminService _translations = translations;

    public async Task<IList<PageListItem>> GetPages() =>
        await _pageRepository.Query()
            .Where(x => !x.IsDeleted)
            .Select(x => new PageListItem(x.Id, x.Name, x.Slug, x.CreatedOn, x.IsPublished))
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
            IsPublished = x.IsPublished
        }).FirstOrDefaultAsync();

    public async Task<long> Create(PageForm model)
    {
        var currentUser = await _backOffice.GetUser();
        var page = new Page { CreatedBy = currentUser, LatestUpdatedBy = currentUser };
        Apply(model, page);
        await _pageService.Create(page);
        return page.Id;
    }

    public async Task<Result> Update(long id, PageForm model)
    {
        var page = await _pageRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (page == null)
        {
            return Result.Fail(ResultErrors.NotFound);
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
    }
}
