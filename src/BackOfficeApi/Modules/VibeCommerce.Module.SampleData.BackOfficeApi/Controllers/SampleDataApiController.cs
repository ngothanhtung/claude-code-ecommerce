using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.SampleData.Services;
using VibeCommerce.Module.SampleData.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.SampleData.BackOfficeApi.Controllers;

/// <summary>Replaces the whole catalog/content with one of the bundled sample data sets (admin only).</summary>
[ApiController]
[RequirePermission(Permissions.SampleData)]
[Route("api/sample-data")]
public class SampleDataApiController(ISampleDataService sampleDataService) : ControllerBase
{
    private readonly ISampleDataService _sampleDataService = sampleDataService;

    [HttpGet]
    public IActionResult Get() => Ok(new { industries = _sampleDataService.GetAvailableIndustries() });

    [HttpPost("reset")]
    public async Task<IActionResult> Reset([FromBody] SampleDataOption model)
    {
        if (model == null || !_sampleDataService.GetAvailableIndustries().Contains(model.Industry))
        {
            return BadRequest(new { error = "Unknown sample data set." });
        }

        await _sampleDataService.ResetToSampleData(model);
        return NoContent();
    }
}
