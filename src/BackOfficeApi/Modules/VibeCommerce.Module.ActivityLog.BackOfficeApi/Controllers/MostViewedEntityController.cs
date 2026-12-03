using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.ActivityLog.BackOffice.Services;
using VibeCommerce.Module.ActivityLog.Models;

namespace VibeCommerce.Module.ActivityLog.BackOfficeApi.Controllers;

[Area("ActivityLog")]
[Authorize(Roles = "admin")]
[Route("api/activitylog")]
public class MostViewedEntityController(IActivityReportService activityReportService) : Controller
{
    private readonly IActivityReportService _activityReportService = activityReportService;

    [HttpGet("most-viewed-entities/{entityTypeId}")]
    public Task<IList<MostViewEntityDto>> GetMostViewedEntities(string entityTypeId) =>
        _activityReportService.GetMostViewedEntities(entityTypeId);
}
