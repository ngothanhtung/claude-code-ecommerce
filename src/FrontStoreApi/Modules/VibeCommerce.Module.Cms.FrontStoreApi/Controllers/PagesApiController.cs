using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Cms.Models;
using VibeCommerce.Module.Cms.Services;
using VibeCommerce.Module.Core.FrontStoreApi.Controllers;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Cms.FrontStoreApi.Controllers;

[Route(Prefix + "/pages")]
public class PagesApiController(
    IRepository<Page> pageRepository,
    IPageCategoryService pageCategoryService,
    IContentLocalizationService contentLocalizationService) : StoreApiControllerBase
{
    private readonly IRepository<Page> _pageRepository = pageRepository;
    private readonly IPageCategoryService _pageCategoryService = pageCategoryService;
    private readonly IContentLocalizationService _contentLocalizationService = contentLocalizationService;

    /// <summary>
    /// A published CMS page; <c>body</c> is sanitised HTML. <c>categories</c>: its page category and that category's
    /// parents, root first (breadcrumb; empty without a category); <c>sectionPages</c>: published pages of the same
    /// category, this one included.
    /// </summary>
    [HttpGet("{id:long}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(long id)
    {
        var page = await _pageRepository.Query().FirstOrDefaultAsync(x => x.Id == id && x.IsPublished && !x.IsDeleted);
        if (page == null)
        {
            return NotFound();
        }

        var categories = await _pageCategoryService.GetTrail(page.PageCategoryId);
        return Ok(new
        {
            page.Id,
            Name = _contentLocalizationService.GetLocalizedProperty(page, nameof(page.Name), page.Name),
            page.Slug,
            Body = _contentLocalizationService.GetLocalizedProperty(page, nameof(page.Body), page.Body),
            Meta = new { Title = page.MetaTitle, Keywords = page.MetaKeywords, Description = page.MetaDescription },
            Categories = categories,
            SectionPages = categories.Count > 0 ? await _pageCategoryService.GetPublishedPages(categories[^1].Id) : []
        });
    }
}
