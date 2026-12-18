using System;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Scalar.AspNetCore;
using VibeCommerce.Hosting;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Infrastructure.Web.ModelBinders;
using VibeCommerce.Module.Core.FrontStorePosApi;
using VibeCommerce.Module.Core.FrontStorePosApi.Security;

// Point-of-sale API: JSON under /pos/v1 for the desktop cash register app (src/FrontStorePos). Staff sign in with bearer
// tokens on a paired device; no cookies, no admin endpoints, no shopper logic (FrontStore modules are not loaded here).
var builder = WebApplication.CreateBuilder(args);
builder.AddVibeCommerce(ModuleKind.FrontStorePosApi);

var services = builder.Services;

// Cashiers sign in with bearer tokens: short access tokens, refresh tokens that last a working day.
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
        options.BearerTokenExpiration = TimeSpan.FromMinutes(15);
        options.RefreshTokenExpiration = TimeSpan.FromHours(12);
    });

// The app calls the API from native code (Rust in the Tauri app), not from a browser origin: no CORS policy.
services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(ClientKey(context), _ => new FixedWindowRateLimiterOptions { PermitLimit = 1200, Window = TimeSpan.FromMinutes(1) }));
    options.AddPolicy(PosRateLimits.Auth, context =>
        RateLimitPartition.GetFixedWindowLimiter(ClientKey(context), _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
    options.AddPolicy(PosRateLimits.Pair, context =>
        RateLimitPartition.GetFixedWindowLimiter(ClientKey(context), _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));
});

services
    .AddControllers(options => options.ModelBinderProviders.Insert(0, new InvariantDecimalModelBinderProvider()))
    .AddVibeModuleParts();
services.AddProblemDetails();
services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
{
    document.Info.Title = "VibeCommerce POS API";
    document.Info.Version = "v1";
    document.Info.Description = "Cash register API for the VibeCommerce POS desktop app. Pair the device with POST /pos/v1/devices/pair, "
        + "then send \"X-Pos-Device: {deviceId}.{secret}\" and \"Authorization: Bearer {accessToken}\" on every request.";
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
app.UsePosDevice();
app.UseAuthentication();
app.UsePosSessionDevice();
app.UseRateLimiter();
app.UseAuthorization();
app.UseVibeRequestLocalization(new QueryStringRequestCultureProvider(), new AcceptLanguageHeaderRequestCultureProvider());

var openApi = app.MapOpenApi();
var docs = app.MapScalarApiReference("/docs", options => options.WithTitle("VibeCommerce POS API"));
var home = app.MapGet("/", () => Results.Redirect("/docs")).ExcludeFromDescription();
// The fallback policy (pos.sell) closes every endpoint that declares nothing; the API reference is opened on
// development machines only, like the back office's /openapi document.
if (app.Environment.IsDevelopment())
{
    openApi.AllowAnonymous();
    docs.AllowAnonymous();
    home.AllowAnonymous();
}
app.MapControllers();
app.UseVibeModules();

app.Run();

// Client IP (behind the reverse proxy when ASPNETCORE_FORWARDEDHEADERS_ENABLED=true).
static string ClientKey(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

// Exposed to WebApplicationFactory in the integration tests.
public partial class Program;
