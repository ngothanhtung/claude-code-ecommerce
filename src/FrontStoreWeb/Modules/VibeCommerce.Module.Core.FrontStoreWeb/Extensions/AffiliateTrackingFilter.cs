using System;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.FrontStoreWeb.Extensions;

/// <summary>
/// Affiliate links (<c>?affiliateid=12</c> or <c>?affiliate=friendly-name</c>) on any storefront page count a visit
/// (once per visitor, affiliate and day) and make the active affiliate the shopper's referrer. A visitor without an
/// account yet (no guest is created just for this) keeps the affiliate and the time of the visit in a cookie until the
/// guest or account exists, i.e. a later request finds one.
/// </summary>
public class AffiliateTrackingFilter(IAffiliateService affiliateService, IWorkContext workContext) : IAsyncActionFilter
{
    public const string CookieName = ".Vibe.Store.Affiliate";
    public const string ClickCookieName = ".Vibe.Store.AffiliateClick";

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
        DateTimeOffset followedOn;
        if (link != null)
        {
            var affiliate = await _affiliateService.FindActive(link);
            if (affiliate == null)
            {
                return;
            }

            affiliateId = affiliate.Id;
            followedOn = DateTimeOffset.UtcNow;
            await CountClick(http, affiliateId);
        }
        else if (!TryReadCookie(http.Request.Cookies[CookieName], out affiliateId, out followedOn))
        {
            return;
        }

        var shopper = await _workContext.FindCurrentUser();
        // Vendor and shipper accounts are not shoppers: a link they follow is kept for nobody.
        if (shopper != null && shopper.AccountType != AccountType.Customer)
        {
            return;
        }

        if (shopper != null)
        {
            await _affiliateService.AssignToCustomer(shopper.Id, affiliateId, followedOn);
            if (http.Request.Cookies.ContainsKey(CookieName))
            {
                http.Response.Cookies.Delete(CookieName);
            }
        }
        else if (link != null)
        {
            var days = _affiliateService.Settings.AttributionDays;
            http.Response.Cookies.Append(CookieName, $"{affiliateId}.{followedOn.ToUnixTimeSeconds()}",
                Options(http, DateTimeOffset.UtcNow.AddDays(days > 0 ? days : 365)));
        }
    }

    /// <summary>One visit per visitor, affiliate and store-local day; page loads only (not script requests).</summary>
    private async Task CountClick(HttpContext http, long affiliateId)
    {
        if (!HttpMethods.IsGet(http.Request.Method) || http.Request.Headers.XRequestedWith == "XMLHttpRequest")
        {
            return;
        }

        var marker = $"{affiliateId}.{StoreTime.Today:yyyyMMdd}";
        if (http.Request.Cookies[ClickCookieName] == marker)
        {
            return;
        }

        var source = AffiliateService.ClickSource(http.Request.Headers.Referer.ToString(), http.Request.Query["utm_source"].ToString(), http.Request.Host.Host);
        await _affiliateService.RecordClick(affiliateId, source);
        http.Response.Cookies.Append(ClickCookieName, marker, Options(http, DateTimeOffset.UtcNow.AddDays(1)));
    }

    /// <summary>"{affiliateId}.{unix seconds}"; a bare id (older cookie) counts as followed now.</summary>
    private static bool TryReadCookie(string value, out long affiliateId, out DateTimeOffset followedOn)
    {
        followedOn = DateTimeOffset.UtcNow;
        if (string.IsNullOrEmpty(value))
        {
            affiliateId = 0;
            return false;
        }

        var parts = value.Split('.');
        if (!long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out affiliateId) || affiliateId <= 0)
        {
            return false;
        }

        if (parts.Length > 1 && long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var seconds))
        {
            followedOn = DateTimeOffset.FromUnixTimeSeconds(Math.Min(seconds, DateTimeOffset.UtcNow.ToUnixTimeSeconds()));
        }

        return true;
    }

    private static CookieOptions Options(HttpContext http, DateTimeOffset expires) => new()
    {
        Expires = expires,
        HttpOnly = true,
        IsEssential = true,
        SameSite = SameSiteMode.Lax,
        Secure = http.Request.IsHttps
    };
}
