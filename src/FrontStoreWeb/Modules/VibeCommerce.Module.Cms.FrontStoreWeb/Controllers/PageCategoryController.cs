using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Cms.Services;

namespace VibeCommerce.Module.Cms.FrontStoreWeb.Controllers;

/// <summary>/{slug} of a page category: its subcategories and published pages.</summary>
[Area("Cms")]
[ApiExplorerSettings(IgnoreApi = true)]
public class PageCategoryController(IPageCategoryService pageCategoryService) : Controller
{
    private readonly IPageCategoryService _pageCategoryService = pageCategoryService;

    public async Task<IActionResult> PageCategoryDetail(long id) =>
        await _pageCategoryService.GetPublished(id) is { } category ? View(category) : NotFound();
}
