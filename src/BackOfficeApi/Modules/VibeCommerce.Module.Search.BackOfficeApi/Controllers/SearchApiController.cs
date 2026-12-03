using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Search.BackOffice.Services;

namespace VibeCommerce.Module.Search.BackOfficeApi.Controllers;

[Area("Search")]
[Authorize(Roles = "admin")]
[Route("api/search")]
public class SearchApiController(ISearchReportService searchReportService) : Controller
{
    private readonly ISearchReportService _searchReportService = searchReportService;

    [HttpGet("most-search-keywords")]
    public async Task<IActionResult> MostSearchKeywords() => Json(await _searchReportService.GetMostSearchedKeywords());
}
