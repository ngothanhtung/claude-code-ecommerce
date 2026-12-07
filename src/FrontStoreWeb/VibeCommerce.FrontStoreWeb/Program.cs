using System;
using System.Net;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.WebEncoders;
using VibeCommerce.FrontStoreWeb;
using VibeCommerce.Hosting;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.ModelBinders;
using VibeCommerce.Module.Core.FrontStoreWeb.Extensions;
using VibeCommerce.Module.Localization.FrontStoreWeb.Extensions;
using VibeCommerce.Module.Localization.FrontStoreWeb.TagHelpers;

var builder = WebApplication.CreateBuilder(args);
builder.AddVibeCommerce(ModuleKind.FrontStoreWeb);

var services = builder.Services;
services.AddStorefrontAuthentication(builder.Configuration);
services.AddScoped<SlugRouteValueTransformer>();
services
    .AddControllersWithViews(options =>
    {
        options.ModelBinderProviders.Insert(0, new InvariantDecimalModelBinderProvider());
        options.Filters.Add<CookieOnlyAutoValidateAntiforgeryTokenAuthorizationFilter>();
        // Vendor and shipper accounts only reach their own portal (/vendor, /shipper); everything else is for customers.
        options.Filters.Add<AccountAudienceFilter>();
        // ?affiliateid= / ?affiliate= links make the affiliate the shopper's referrer.
        options.Filters.Add<AffiliateTrackingFilter>();
    })
    .AddViewLocalization()
    .AddDataAnnotationsLocalization(o =>
    {
        o.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(null);
    })
    // System.Text.Json, shaped like the former Newtonsoft output (camelCase incl. dictionary keys, lenient input).
    .AddJsonOptions(options => VibeJson.ConfigureWeb(options.JsonSerializerOptions))
    .AddVibeModuleParts();
services.Configure<RazorViewEngineOptions>(options => options.ViewLocationExpanders.Add(new ThemeableViewLocationExpander()));
services.AddScoped<ITagHelperComponent, LanguageDirectionTagHelperComponent>();
services.AddAntiforgery(options =>
{
    options.HeaderName = "X-XSRF-Token";
    options.Cookie.Name = ".Vibe.Store.Antiforgery";
    // Not PathBase (the language prefix): one token cookie for every language of the site.
    options.Cookie.Path = "/";
});
services.AddCloudscribePagination();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseWhen(
        context => !context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase),
        a => a.UseExceptionHandler("/Home/Error"));
    app.UseHsts();
}

app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase),
    a => a.UseStatusCodePagesWithReExecute("/Home/ErrorWithCode/{0}"));

app.UseHttpsRedirection();
// Language prefix (/en/…) -> PathBase + request language; before static files so "~/" asset URLs under a prefix resolve.
app.UseStorefrontCulturePrefix();
app.UseStorefrontStaticFiles();
app.UseThemePreview();
app.UseVibeUserContent();
app.UseRouting();
app.UseCookiePolicy();
app.UseAuthentication();
app.UseAuthorization();
app.UseVibeRequestLocalization(new StorefrontCultureProvider());
app.MapDynamicControllerRoute<SlugRouteValueTransformer>("/{**slug}");
app.MapControllerRoute(name: "areas", pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.UseVibeModules();

app.Run();
