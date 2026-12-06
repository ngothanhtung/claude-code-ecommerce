using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Search.BackOffice.Services;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Search.BackOfficeApi.Controllers;

[Area("Search")]
[RequirePermission(Permissions.DashboardView)]
[Route("api/search")]
public class SearchApiController(ISearchReportService searchReportService) : Controller
{
    private readonly ISearchReportService _searchReportService = searchReportService;

    [HttpGet("most-search-keywords")]
    public async Task<IActionResult> MostSearchKeywords() => Json(await _searchReportService.GetMostSearchedKeywords());
}
