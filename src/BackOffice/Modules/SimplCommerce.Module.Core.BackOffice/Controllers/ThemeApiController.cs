using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimplCommerce.Infrastructure.Web;
using SimplCommerce.Module.Core.BackOffice.ViewModels;
using SimplCommerce.Module.Core.ViewModels;
using SimplCommerce.Module.Core.Services;

namespace SimplCommerce.Module.Core.BackOffice.Controllers
{
    [Area("Core")]
    [Authorize(Roles = "admin")]
    [Route("api/themes")]
    public class ThemeApiController : Controller
    {
        private readonly IThemeService _themeService;

        public ThemeApiController(IThemeService themeService)
        {
            _themeService = themeService;
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            var themes = await _themeService.GetInstalledThemes();
            return Json(themes);
        }

        [HttpGet("{themeName}/thumbnail")]
        public IActionResult Thumbnail(string themeName)
        {
            var path = _themeService.GetThumbnailPath(themeName);
            return path == null ? NotFound() : PhysicalFile(path, "image/png");
        }

        [HttpDelete("{themeName}")]
        public IActionResult Delete(string themeName)
        {
            if (ThemeResolver.IsDefault(themeName))
            {
                return BadRequest(new { error = "The default theme cannot be deleted." });
            }

            if (!ThemeResolver.IsInstalled(themeName))
            {
                return NotFound();
            }

            _themeService.Delete(themeName);
            return NoContent();
        }

        [HttpPost("use-theme")]
        public async Task<IActionResult> Post([FromBody] ThemeListItem model)
        {
            if (ModelState.IsValid && !ThemeResolver.IsInstalled(model.Name))
            {
                ModelState.AddModelError(nameof(model.Name), "Theme is not installed.");
            }

            if (ModelState.IsValid)
            {
                await _themeService.SetCurrentTheme(model.Name);

                return Accepted();
            }
            return BadRequest(ModelState);
        }

        [HttpGet("{themeName}/download")]
        public IActionResult Download(string themeName)
        {
            var filePath = _themeService.PackTheme(themeName);
            var fileStream = new FileStream(filePath, FileMode.Open);
            return File(fileStream, "application/octet-stream", $"{themeName}.zip");
        }
    }
}
