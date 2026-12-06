using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Core.FrontStoreWeb.Controllers;

/// <summary>
/// Affiliate short links: <c>/go/{code}</c> redirects to the store page with the affiliate's parameter, where
/// <c>AffiliateTrackingFilter</c> counts the visit and remembers the affiliate like any affiliate link.
/// </summary>
public class AffiliateShortLinkController(IAffiliateService affiliateService) : Controller
{
    private readonly IAffiliateService _affiliateService = affiliateService;

    [HttpGet("go/{code}")]
    public async Task<IActionResult> Open(string code)
    {
        var url = await _affiliateService.OpenShortLink(code);

        // An unknown or paused link still lands on the store, never on an error page.
        return Redirect(url ?? Url.Content("~/"));
    }
}
