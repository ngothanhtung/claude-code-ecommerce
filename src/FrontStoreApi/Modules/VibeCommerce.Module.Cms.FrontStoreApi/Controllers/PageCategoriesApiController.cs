using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Cms.Services;
using VibeCommerce.Module.Core.FrontStoreApi.Controllers;

namespace VibeCommerce.Module.Cms.FrontStoreApi.Controllers;

[Route(Prefix + "/page-categories")]
public class PageCategoriesApiController(IPageCategoryService pageCategoryService) : StoreApiControllerBase
{
    private readonly IPageCategoryService _pageCategoryService = pageCategoryService;

    /// <summary>
    /// A published page category (slug entity type "PageCategory"): <c>parents</c> root first (breadcrumb),
    /// published <c>children</c> and <c>pages</c> by display order. A hidden parent hides its subcategories.
    /// </summary>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(StorePageCategory), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(long id) =>
        await _pageCategoryService.GetPublished(id) is { } category ? Ok(category) : NotFound();
}
