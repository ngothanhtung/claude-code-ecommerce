using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Localization;

namespace VibeCommerce.Module.Localization.FrontStoreWeb.Extensions
{
    /// <summary>
    /// Storefront language from the URL: "/en/rau-cu" is English, "/rau-cu" is the default language.
    /// The prefix moves into PathBase, so routing, slugs and static files see the plain path and every URL the
    /// app generates (tag helpers, Url.Action, "~/") keeps the prefix. "/vi/…" for the default language
    /// redirects to "/…". Requests without a prefix that are not page loads (AJAX/fetch calls to fixed URLs
    /// such as /cart/add-item) use the language of the last page the shopper opened (cookie).
    /// </summary>
    public static class StorefrontCulture
    {
        public const string CookieName = ".Vibe.Store.Culture";
        private const string CultureItem = "vibe.culture";
        private const string RootPathBaseItem = "vibe.culture.root";

        public static IApplicationBuilder UseStorefrontCulturePrefix(this IApplicationBuilder app) => app.Use(async (context, next) =>
        {
            // Re-executed requests (status-code pages, error handler) keep the language of the original request.
            if (!context.Items.ContainsKey(CultureItem))
            {
                if (Resolve(context))
                {
                    return; // redirected
                }
            }

            await next();
        });

        /// <summary>The language chosen for this request (always one of the enabled languages).</summary>
        public static string CurrentCulture(HttpContext context) =>
            context.Items[CultureItem] as string ?? GlobalConfiguration.DefaultCulture;

        /// <summary>URL of the current page in <paramref name="cultureId"/> (path + query, under the app's own PathBase).</summary>
        public static string UrlFor(HttpContext context, string cultureId)
        {
            var root = context.Items[RootPathBaseItem] as PathString? ?? context.Request.PathBase;
            var ids = GlobalConfiguration.Cultures.Select(c => c.Id).ToList();
            var path = CulturePrefix.PathFor(cultureId, GlobalConfiguration.DefaultCulture, ids, context.Request.Path.Value);
            return root.Add(path) + context.Request.QueryString;
        }

        private static bool Resolve(HttpContext context)
        {
            var request = context.Request;
            var ids = GlobalConfiguration.Cultures.Select(c => c.Id).ToList();
            var defaultCulture = GlobalConfiguration.DefaultCulture;
            context.Items[RootPathBaseItem] = request.PathBase;

            var path = request.Path.Value ?? "/";
            var segmentEnd = path.IndexOf('/', 1);
            var segment = path.Length > 1 ? (segmentEnd < 0 ? path[1..] : path[1..segmentEnd]) : string.Empty;
            if (CulturePrefix.TryMatch(segment, ids, out var culture))
            {
                var rest = segmentEnd < 0 ? "/" : path[segmentEnd..];
                var canonical = CulturePrefix.For(culture, ids);
                var isRead = HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method);
                if (isRead && (string.Equals(culture, defaultCulture, StringComparison.OrdinalIgnoreCase) || segment != canonical))
                {
                    // One URL per page and language: /vi/x -> /x, /EN/x or /en-us/x -> /en/x.
                    var target = request.PathBase.Add(CulturePrefix.PathFor(culture, defaultCulture, ids, rest)) + request.QueryString;
                    context.Response.Redirect(target, permanent: true);
                    return true;
                }

                if (!string.Equals(culture, defaultCulture, StringComparison.OrdinalIgnoreCase))
                {
                    request.PathBase = request.PathBase.Add("/" + segment);
                    request.Path = rest;
                }

                Set(context, culture, remember: true);
                return false;
            }

            if (IsPageLoad(request))
            {
                Set(context, defaultCulture, remember: true);
            }
            else
            {
                var saved = request.Cookies[CookieName];
                var current = ids.FirstOrDefault(id => string.Equals(id, saved, StringComparison.OrdinalIgnoreCase)) ?? defaultCulture;
                if (!string.Equals(current, defaultCulture, StringComparison.OrdinalIgnoreCase))
                {
                    // Links rendered into AJAX responses (cart popup, quick views) keep the shopper's language prefix.
                    request.PathBase = request.PathBase.Add("/" + CulturePrefix.For(current, ids));
                }

                Set(context, current, remember: false);
            }

            return false;
        }

        private static void Set(HttpContext context, string culture, bool remember)
        {
            context.Items[CultureItem] = culture;
            if (remember && context.Request.Cookies[CookieName] != culture)
            {
                context.Response.Cookies.Append(CookieName, culture, new CookieOptions
                {
                    Path = "/",
                    HttpOnly = true,
                    IsEssential = true,
                    SameSite = SameSiteMode.Lax,
                    Secure = context.Request.IsHttps,
                    MaxAge = TimeSpan.FromDays(365),
                });
            }
        }

        private static bool IsPageLoad(HttpRequest request)
        {
            if (!HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method))
            {
                return false;
            }

            var mode = request.Headers["Sec-Fetch-Mode"].ToString();
            if (mode.Length > 0)
            {
                return mode == "navigate";
            }

            return request.Headers.XRequestedWith.Count == 0 && request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>Feeds the language chosen by <see cref="StorefrontCulture"/> to the request-localization middleware.</summary>
    public sealed class StorefrontCultureProvider : RequestCultureProvider
    {
        public override Task<ProviderCultureResult> DetermineProviderCultureResult(HttpContext httpContext) =>
            Task.FromResult(new ProviderCultureResult(StorefrontCulture.CurrentCulture(httpContext)));
    }
}
