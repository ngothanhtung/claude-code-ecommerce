using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Module.Core.Extensions;

namespace VibeCommerce.Module.Localization;

public class EfRequestCultureProvider : RequestCultureProvider
{
    /// <summary>
    /// The signed-in user's saved language. Anonymous requests are skipped: asking the work context would create
    /// a guest account for every cookie-less request (bots, headless API calls), and guests use the default language.
    /// </summary>
    public override async Task<ProviderCultureResult> DetermineProviderCultureResult(HttpContext httpContext)
    {
        if (httpContext.User?.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        var workContext = httpContext.RequestServices.GetRequiredService<IWorkContext>();
        var user = await workContext.GetCurrentUser();
        var culture = user.Culture;

        if (culture == null)
        {
            return null;
        }

        return new ProviderCultureResult(culture);
    }
}