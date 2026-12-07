using System;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Scalar.AspNetCore;
using VibeCommerce.Hosting;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Infrastructure.Web.ModelBinders;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStoreApi;

// Headless storefront API: JSON under /store/v1 for any client (Next.js storefront, mobile app…).
// The theme-based storefront (FrontStoreWeb) keeps running separately and uses the same Core services.
var builder = WebApplication.CreateBuilder(args);
builder.AddVibeCommerce(ModuleKind.FrontStoreApi);

var services = builder.Services;

// Shoppers sign in with bearer tokens (no cookies): Identity's bearer scheme is this host's default.
services
    .AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.BearerScheme;
        options.DefaultAuthenticateScheme = IdentityConstants.BearerScheme;
        options.DefaultChallengeScheme = IdentityConstants.BearerScheme;
        options.DefaultSignInScheme = IdentityConstants.BearerScheme;
    })
    .AddBearerToken(IdentityConstants.BearerScheme, options =>
    {
        options.BearerTokenExpiration = TimeSpan.FromHours(1);
        options.RefreshTokenExpiration = TimeSpan.FromDays(30);
    });

// Any origin unless FrontStoreApi:AllowedOrigins lists some: the API uses bearer tokens, not cookies.
var allowedOrigins = builder.Configuration.GetSection("FrontStoreApi:AllowedOrigins").Get<string[]>() ?? [];
services.AddCors(options => options.AddDefaultPolicy(policy =>
{
    if (allowedOrigins.Length > 0)
    {
        policy.WithOrigins(allowedOrigins);
    }
    else
    {
        policy.AllowAnyOrigin();
    }

    policy.AllowAnyHeader().AllowAnyMethod().WithExposedHeaders(WorkContext.GuestTokenHeader);
}));

services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(ClientKey(context), _ => new FixedWindowRateLimiterOptions { PermitLimit = 600, Window = TimeSpan.FromMinutes(1) }));
    options.AddPolicy(RateLimits.Auth, context =>
        RateLimitPartition.GetFixedWindowLimiter(ClientKey(context), _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
    // Per account when signed in (shoppers behind one storefront server share its IP), else per IP.
    options.AddPolicy(RateLimits.GiftCards, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.User.Identity?.IsAuthenticated == true ? "user:" + context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value : ClientKey(context),
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

services
    .AddControllers(options =>
    {
        options.ModelBinderProviders.Insert(0, new InvariantDecimalModelBinderProvider());
        // Vendor and shipper tokens only reach store/v1/vendor/… and store/v1/shipper/…; the rest of the API is for customers.
        options.Filters.Add<VibeCommerce.Infrastructure.Web.AccountAudienceFilter>();
    })
    .AddVibeModuleParts();
services.AddProblemDetails();
services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
{
    document.Info.Title = "VibeCommerce Store API";
    document.Info.Version = "v1";
    document.Info.Description = "Headless storefront API. Sign in with POST /store/v1/auth/login and send \"Authorization: Bearer {accessToken}\". "
        + "Guests send the X-Guest-Token header returned by the API. Language: Accept-Language or ?culture=.";
    return System.Threading.Tasks.Task.CompletedTask;
}));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
    app.UseHsts();
}

app.UseStatusCodePages();
app.UseHttpsRedirection();
app.UseVibeUserContent();
app.UseRouting();
app.UseCors();
// After authentication: the gift card policy partitions by account.
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
// An explicit ?culture= or Accept-Language wins over the signed-in shopper's saved language.
app.UseVibeRequestLocalization(new QueryStringRequestCultureProvider(), new AcceptLanguageHeaderRequestCultureProvider());

app.MapOpenApi();
app.MapScalarApiReference("/docs", options => options.WithTitle("VibeCommerce Store API"));
app.MapGet("/", () => Results.Redirect("/docs")).ExcludeFromDescription();
app.MapControllers();
app.UseVibeModules();

app.Run();

// Client IP (behind the reverse proxy when ASPNETCORE_FORWARDEDHEADERS_ENABLED=true).
static string ClientKey(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
