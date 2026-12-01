using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using SimplCommerce.Module.Core.Extensions;

namespace SimplCommerce.Module.Core.Areas.Core.Controllers
{
    /// <summary>
    /// Hosts the React + shadcn/ui admin (built from /admin-ui into wwwroot/admin-app) at /admin.
    /// The legacy AngularJS admin is still available at /legacy-admin.
    /// </summary>
    [Area("Core")]
    [Authorize(Roles = "admin, vendor")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public class AdminAppController : Controller
    {
        private readonly IAntiforgery _antiforgery;
        private readonly IWebHostEnvironment _environment;
        private readonly IWorkContext _workContext;
        private readonly IConfiguration _configuration;

        public AdminAppController(IAntiforgery antiforgery, IWebHostEnvironment environment, IWorkContext workContext, IConfiguration configuration)
        {
            _antiforgery = antiforgery;
            _environment = environment;
            _workContext = workContext;
            _configuration = configuration;
        }

        [HttpGet("admin")]
        [HttpGet("admin/{**path}")]
        public IActionResult Index()
        {
            // API calls made with the auth cookie must echo this token in the X-XSRF-Token header.
            var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
            HttpContext.Response.Cookies.Append("XSRF-TOKEN", tokens.RequestToken,
                new CookieOptions { HttpOnly = false, IsEssential = true, SameSite = SameSiteMode.Strict });

            var indexFile = Path.Combine(_environment.WebRootPath, "admin-app", "index.html");
            if (!System.IO.File.Exists(indexFile))
            {
                return Content("The admin app has not been built. Run `npm install && npm run build` in /admin-ui, or use /legacy-admin.", "text/plain");
            }

            Response.Headers.CacheControl = "no-store";
            return PhysicalFile(indexFile, "text/html; charset=utf-8");
        }

        [HttpGet("api/admin-shell/me")]
        public async Task<IActionResult> Me()
        {
            var user = await _workContext.GetCurrentUser();
            return Json(new
            {
                user.Id,
                user.FullName,
                user.Email,
                IsAdmin = User.IsInRole("admin"),
                IsVendor = User.IsInRole("vendor"),
                CurrencyCulture = _configuration["Global.CurrencyCulture"] ?? "en-US",
                CurrencyDecimalPlace = int.TryParse(_configuration["Global.CurrencyDecimalPlace"], out var places) ? places : 2,
                LegacyAdminUrl = "/legacy-admin",
                StorefrontUrl = "/"
            });
        }
    }
}
