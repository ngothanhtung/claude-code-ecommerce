using System;
using System.Net;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Net.Http.Headers;
using VibeCommerce.Infrastructure.Security;

namespace VibeCommerce.FrontStoreWeb;

public static class StorefrontExtensions
{
    /// <summary>
    /// Shopper sign-in: the Identity application cookie (named .Vibe.Store so it never clashes with the
    /// back office cookie, even on localhost) plus Facebook/Google when their keys are configured.
    /// </summary>
    public static IServiceCollection AddStorefrontAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var authentication = services.AddAuthentication();
        if (!string.IsNullOrEmpty(configuration["Authentication:Facebook:AppId"]))
        {
            authentication.AddFacebook(x =>
            {
                x.AppId = configuration["Authentication:Facebook:AppId"];
                x.AppSecret = configuration["Authentication:Facebook:AppSecret"];
                x.Events = new OAuthEvents { OnRemoteFailure = HandleRemoteLoginFailure };
            });
        }

        if (!string.IsNullOrEmpty(configuration["Authentication:Google:ClientId"]))
        {
            authentication.AddGoogle(x =>
            {
                x.ClientId = configuration["Authentication:Google:ClientId"];
                x.ClientSecret = configuration["Authentication:Google:ClientSecret"];
                x.Events = new OAuthEvents { OnRemoteFailure = HandleRemoteLoginFailure };
            });
        }

        services.ConfigureApplicationCookie(x =>
        {
            x.Cookie.Name = ".Vibe.Store";
            x.LoginPath = new PathString("/login");
            x.Events.OnRedirectToLogin = context => RedirectOrStatus(context, HttpStatusCode.Unauthorized);
            x.Events.OnRedirectToAccessDenied = context => RedirectOrStatus(context, HttpStatusCode.Forbidden);
            // Sessions from before the cookie path was pinned to "/" sit under a language prefix (/en): drop that copy too.
            x.Events.OnSigningOut = context =>
            {
                if (context.Request.PathBase.HasValue)
                {
                    context.Response.Cookies.Delete(context.Options.Cookie.Name, new CookieOptions { Path = context.Request.PathBase });
                }

                return Task.CompletedTask;
            };
        });
        services.ConfigureExternalCookie(x => x.Cookie.Name = ".Vibe.Store.External");
        // The language prefix (/en/…) is moved into PathBase, and cookie authentication scopes its cookies to PathBase
        // unless a path is set: a sign-in on /en/… would then not be sent to pages of another language. Every sign-in
        // cookie (application, external, two-factor) covers the whole site.
        services.PostConfigureAll<CookieAuthenticationOptions>(x => x.Cookie.Path = "/");
        return services;
    }

    public static IApplicationBuilder UseStorefrontStaticFiles(this IApplicationBuilder app)
    {
        var development = app.ApplicationServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
        app.UseStaticFiles(new StaticFileOptions
        {
            OnPrepareResponse = context =>
            {
                var headers = context.Context.Response.GetTypedHeaders();
                headers.CacheControl = development
                    ? new CacheControlHeaderValue { NoCache = true, NoStore = true }
                    : new CacheControlHeaderValue { Public = true, MaxAge = TimeSpan.FromDays(60) };
            }
        });
        return app;
    }

    /// <summary>
    /// ?previewTheme=&lt;Name&gt; (link from the back office "Xem thử" button) stores the theme in the
    /// "theme" cookie for an hour, ?previewTheme= clears it. Only installed themes are accepted.
    /// </summary>
    public static IApplicationBuilder UseThemePreview(this IApplicationBuilder app)
    {
        return app.Use(async (context, next) =>
        {
            if (context.Request.Query.TryGetValue("previewTheme", out var value))
            {
                var theme = value.ToString();
                if (string.IsNullOrEmpty(theme))
                {
                    context.Response.Cookies.Delete("theme");
                }
                else if (VibeCommerce.Infrastructure.Web.ThemeResolver.IsInstalled(theme))
                {
                    context.Response.Cookies.Append("theme", theme, new CookieOptions
                    {
                        MaxAge = TimeSpan.FromHours(1),
                        HttpOnly = true,
                        IsEssential = true,
                        SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax
                    });
                }

                context.Response.Redirect(context.Request.PathBase + context.Request.Path);
                return;
            }

            await next();
        });
    }

    private static Task RedirectOrStatus(RedirectContext<CookieAuthenticationOptions> context, HttpStatusCode status)
    {
        if (context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = (int)status;
            return Task.CompletedTask;
        }

        // A portal page (/vendor/…, /shipper/…) asks for that portal's sign-in, also when a customer is signed in.
        if (AccountAudiences.PortalOfPath(context.Request.Path) is { } portal)
        {
            var returnUrl = context.Request.PathBase + context.Request.Path + context.Request.QueryString;
            context.Response.Redirect($"{context.Request.PathBase}{AccountAudiences.PortalPath(portal)}/login?returnUrl={Uri.EscapeDataString(returnUrl)}");
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    }

    private static Task HandleRemoteLoginFailure(RemoteFailureContext ctx)
    {
        ctx.Response.Redirect("/login");
        ctx.HandleResponse();
        return Task.CompletedTask;
    }
}
