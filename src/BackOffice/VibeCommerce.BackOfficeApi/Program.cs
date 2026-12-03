using VibeCommerce.Infrastructure.Json;
using System;
using System.Net;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Net.Http.Headers;
using VibeCommerce.Hosting;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.ModelBinders;

var builder = WebApplication.CreateBuilder(args);
builder.AddVibeCommerce(ModuleKind.BackOffice);

var services = builder.Services;
services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = ".Vibe.BackOffice";
    options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Strict;
    options.Cookie.SecurePolicy = Microsoft.AspNetCore.Http.CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    // The SPA handles navigation; the API only answers with status codes.
    options.Events.OnRedirectToLogin = context => Status(context.HttpContext, HttpStatusCode.Unauthorized);
    options.Events.OnRedirectToAccessDenied = context => Status(context.HttpContext, HttpStatusCode.Forbidden);
});
services.AddAntiforgery(options =>
{
    options.HeaderName = "X-XSRF-Token";
    options.Cookie.Name = ".Vibe.BackOffice.Antiforgery";
    options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Strict;
});
services
    .AddControllers(options =>
    {
        options.ModelBinderProviders.Insert(0, new InvariantDecimalModelBinderProvider());
        options.Filters.Add<CookieOnlyAutoValidateAntiforgeryTokenAuthorizationFilter>();
    })
    .AddDataAnnotationsLocalization(o => o.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(null))
    // System.Text.Json, shaped like the former Newtonsoft output (camelCase incl. dictionary keys, lenient input).
    .AddJsonOptions(options => VibeJson.ConfigureWeb(options.JsonSerializerOptions))
    .AddVibeModuleParts();
services.AddOpenApi();
services.AddProblemDetails();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    // index.html must never be cached (it names the hashed bundles); the bundles can be cached forever.
    OnPrepareResponse = context =>
    {
        var headers = context.Context.Response.GetTypedHeaders();
        headers.CacheControl = context.File.Name == "index.html"
            ? new CacheControlHeaderValue { NoStore = true }
            : new CacheControlHeaderValue { Public = true, MaxAge = TimeSpan.FromDays(365) };
    }
});
app.UseVibeUserContent();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseVibeRequestLocalization();
app.MapControllers();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Client-side routes of the SPA (/products/12, /orders...) fall back to index.html; unknown /api routes stay 404.
app.MapFallbackToFile("{*path:regex(^(?!api/).*$)}", "index.html", new StaticFileOptions
{
    OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "no-store"
});
app.UseVibeModules();

app.Run();

static Task Status(HttpContext context, HttpStatusCode status)
{
    context.Response.StatusCode = (int)status;
    return Task.CompletedTask;
}
