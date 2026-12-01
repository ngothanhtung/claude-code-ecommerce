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
using SimplCommerce.FrontStoreWeb;
using SimplCommerce.Hosting;
using SimplCommerce.Infrastructure;
using SimplCommerce.Infrastructure.Modules;
using SimplCommerce.Infrastructure.Web;
using SimplCommerce.Infrastructure.Web.ModelBinders;
using SimplCommerce.Module.Core.FrontStore.Extensions;
using SimplCommerce.Module.Localization.FrontStore.TagHelpers;

var builder = WebApplication.CreateBuilder(args);
builder.AddSimplCommerce(ModuleKind.FrontStore);

var services = builder.Services;
services.AddStorefrontAuthentication(builder.Configuration);
services.AddScoped<SlugRouteValueTransformer>();
services
    .AddControllersWithViews(options =>
    {
        options.ModelBinderProviders.Insert(0, new InvariantDecimalModelBinderProvider());
        options.Filters.Add<CookieOnlyAutoValidateAntiforgeryTokenAuthorizationFilter>();
    })
    .AddViewLocalization()
    .AddDataAnnotationsLocalization(o =>
    {
        o.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(null);
    })
    .AddNewtonsoftJson()
    .AddSimplModuleParts();
services.Configure<RazorViewEngineOptions>(options => options.ViewLocationExpanders.Add(new ThemeableViewLocationExpander()));
services.AddScoped<ITagHelperComponent, LanguageDirectionTagHelperComponent>();
services.AddAntiforgery(options =>
{
    options.HeaderName = "X-XSRF-Token";
    options.Cookie.Name = ".Simpl.Store.Antiforgery";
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
app.UseStorefrontStaticFiles();
app.UseThemePreview();
app.UseSimplUserContent();
app.UseRouting();
app.UseCookiePolicy();
app.UseAuthentication();
app.UseAuthorization();
app.UseSimplRequestLocalization();
app.MapDynamicControllerRoute<SlugRouteValueTransformer>("/{**slug}");
app.MapControllerRoute(name: "areas", pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.UseSimplModules();

app.Run();
