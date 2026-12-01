using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimplCommerce.Module.SampleData.Services;
using SimplCommerce.Module.SampleData.ViewModels;

namespace SimplCommerce.Module.SampleData.BackOffice.Controllers
{
    /// <summary>Replaces the whole catalog/content with one of the bundled sample data sets (admin only).</summary>
    [ApiController]
    [Authorize(Roles = "admin")]
    [Route("api/sample-data")]
    public class SampleDataApiController : ControllerBase
    {
        private readonly ISampleDataService _sampleDataService;

        public SampleDataApiController(ISampleDataService sampleDataService)
        {
            _sampleDataService = sampleDataService;
        }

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
}
