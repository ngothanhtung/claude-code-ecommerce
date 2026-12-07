using System;
using System.Net;
using System.Threading.RateLimiting;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VibeCommerce.Hosting;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.ModelBinders;
using VibeCommerce.Module.Core.BackOfficeApi.Filters;

var builder = WebApplication.CreateBuilder(args);
builder.AddVibeCommerce(ModuleKind.BackOfficeApi);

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
// Re-check the staff account every minute: disabling it, changing its roles or "sign out everywhere" (new security
// stamp) ends its sessions quickly instead of after the default 30 minutes.
services.Configure<Microsoft.AspNetCore.Identity.SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.FromMinutes(1));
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
        // Staff without two-step sign-in while the store requires it reach only their account pages; changes are audited.
        options.Filters.Add<TwoFactorRequiredFilter>();
        options.Filters.Add<AuditLogFilter>();
    })
    .AddDataAnnotationsLocalization(o => o.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(null))
    // System.Text.Json, shaped like the former Newtonsoft output (camelCase incl. dictionary keys, lenient input).
    .AddJsonOptions(options => VibeJson.ConfigureWeb(options.JsonSerializerOptions))
    .AddVibeModuleParts();
services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(BackOfficeRateLimits.Auth, context =>
        RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});
services.AddOpenApi();
services.AddProblemDetails();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseVibeUserContent();
app.UseRouting();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.UseVibeRequestLocalization();
app.MapControllers();
if (app.Environment.IsDevelopment())
{
    // The API description stays readable without signing in during development (the fallback policy closes everything else).
    app.MapOpenApi().AllowAnonymous();
}

app.UseVibeModules();

app.Run();

static Task Status(HttpContext context, HttpStatusCode status)
{
    context.Response.StatusCode = (int)status;
    return Task.CompletedTask;
}
