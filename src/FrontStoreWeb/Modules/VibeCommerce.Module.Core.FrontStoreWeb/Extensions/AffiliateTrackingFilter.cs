using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Core.FrontStoreWeb.Extensions;

/// <summary>
/// Affiliate links (<c>?affiliateid=12</c> or <c>?affiliate=friendly-name</c>) on any storefront page make the active
/// affiliate the shopper's referrer. A visitor without an account yet (no guest is created just for this) keeps the
/// affiliate in a cookie until the guest or account exists, i.e. a later request finds one.
/// </summary>
public class AffiliateTrackingFilter(IAffiliateService affiliateService, IWorkContext workContext) : IAsyncActionFilter
{
    public const string CookieName = ".Vibe.Store.Affiliate";
    private static readonly TimeSpan CookieLifetime = TimeSpan.FromDays(30);

    private readonly IAffiliateService _affiliateService = affiliateService;
    private readonly IWorkContext _workContext = workContext;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        await Track(context.HttpContext);
        await next();
    }

    private async Task Track(HttpContext http)
    {
        var link = AffiliateLink.Read(http.Request.Query);
        long affiliateId;
        if (link != null)
        {
            var affiliate = await _affiliateService.FindActive(link);
            if (affiliate == null)
            {
                return;
            }

            affiliateId = affiliate.Id;
        }
        else if (!long.TryParse(http.Request.Cookies[CookieName], out affiliateId))
        {
            return;
        }

        var shopper = await _workContext.FindCurrentUser();
        if (shopper != null)
        {
            await _affiliateService.AssignToCustomer(shopper.Id, affiliateId);
            if (http.Request.Cookies.ContainsKey(CookieName))
            {
                http.Response.Cookies.Delete(CookieName);
            }
        }
        else if (link != null)
        {
            http.Response.Cookies.Append(CookieName, affiliateId.ToString(), new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.Add(CookieLifetime),
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = http.Request.IsHttps
            });
        }
    }
}
