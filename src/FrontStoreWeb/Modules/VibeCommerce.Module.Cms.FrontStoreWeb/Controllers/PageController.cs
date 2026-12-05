using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Cms.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Cms.Models;
using VibeCommerce.Module.Cms.Services;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Cms.FrontStoreWeb.Controllers;

[Area("Cms")]
[ApiExplorerSettings(IgnoreApi = true)]
public class PageController(
    IRepository<Page> pageRepository,
    IPageCategoryService pageCategoryService,
    IContentLocalizationService contentLocalizationService) : Controller
{
    private readonly IRepository<Page> _pageRepository = pageRepository;
    private readonly IPageCategoryService _pageCategoryService = pageCategoryService;
    private readonly IContentLocalizationService _contentLocalizationService = contentLocalizationService;

    public async Task<IActionResult> PageDetail(long id)
    {
        var page = _pageRepository.Query().FirstOrDefault(x => x.Id == id && x.IsPublished && !x.IsDeleted);
        if (page == null)
        {
            return NotFound();
        }

        var trail = await _pageCategoryService.GetTrail(page.PageCategoryId);
        var model = new PageVm
        {
            Id = page.Id,
            Name = _contentLocalizationService.GetLocalizedProperty(page, nameof(page.Name), page.Name),
            Body = _contentLocalizationService.GetLocalizedProperty(page, nameof(page.Body), page.Body),
            MetaTitle = page.MetaTitle,
            MetaKeywords = page.MetaKeywords,
            MetaDescription = page.MetaDescription,
            Trail = trail,
            SectionPages = trail.Count > 0 ? await _pageCategoryService.GetPublishedPages(trail.Last().Id) : []
        };

        return View(model);
    }
}
