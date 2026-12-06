using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Orders.BackOffice.Services;
using VibeCommerce.Module.Orders.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Orders.BackOfficeApi.Controllers;

/// <summary>Sales figures for the back-office dashboard (shadcn dashboard-01); see <see cref="ISalesReportService"/>.</summary>
[Area("Orders")]
[RequirePermission(Permissions.DashboardView)]
[Route("api/dashboard")]
[ApiController]
public class DashboardApiController(ISalesReportService salesReportService) : ControllerBase
{
    private readonly ISalesReportService _salesReportService = salesReportService;

    [HttpGet("sales")]
    public Task<SalesReport> Sales() => _salesReportService.GetSales();
}
