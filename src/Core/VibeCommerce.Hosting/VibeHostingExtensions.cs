using System;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Net.Http.Headers;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Localization;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Infrastructure.Templates;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Localization;
using VibeCommerce.Module.Localization.Extensions;

namespace VibeCommerce.Hosting
{
    public static class VibeHostingExtensions
    {
        public const string MigrationsAssembly = "VibeCommerce.Migrations";

        /// <summary>
        /// Registers everything both hosts share. The host adds its own web stack (MVC + views for the
        /// storefront, API controllers for the back office) and its own authentication cookie.
        /// </summary>
        public static WebApplicationBuilder AddVibeCommerce(this WebApplicationBuilder builder, ModuleKind hostKind)
        {
            var configuration = builder.Configuration;
            var environment = builder.Environment;
            var connectionString = configuration.GetConnectionString("DefaultConnection");

            configuration.AddEntityFrameworkConfig(options => options.UseNpgsql(connectionString));

            GlobalConfiguration.WebRootPath = environment.WebRootPath;
            GlobalConfiguration.ContentRootPath = environment.ContentRootPath;
            GlobalConfiguration.HostKind = hostKind;
            GlobalConfiguration.UserContentPath = ResolvePath(environment, configuration["Storage:LocalPath"])
                ?? Path.Combine(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), "user-content");
            Directory.CreateDirectory(GlobalConfiguration.UserContentPath);
            EnsurePlaceholderImage(GlobalConfiguration.UserContentPath);

            if (hostKind == ModuleKind.FrontStore)
            {
                GlobalConfiguration.StorefrontContentRootPath = environment.ContentRootPath;
                GlobalConfiguration.StorefrontWebRootPath = environment.WebRootPath;
            }
            else
            {
                GlobalConfiguration.StorefrontContentRootPath = ResolvePath(environment, configuration["FrontStore:ContentRootPath"]);
                GlobalConfiguration.StorefrontWebRootPath = GlobalConfiguration.StorefrontContentRootPath == null
                    ? null
                    : Path.Combine(GlobalConfiguration.StorefrontContentRootPath, "wwwroot");
            }

            var services = builder.Services;
            services.AddModules(environment.ContentRootPath, hostKind);
            services.AddVibeDataStore(configuration, environment.IsDevelopment());
            services.AddSimplIdentity();
            services.AddHttpClient();
            services.AddMemoryCache();
            services.AddTransient(typeof(IRepository<>), typeof(Repository<>));
            services.AddTransient(typeof(IRepositoryWithTypedId<,>), typeof(RepositoryWithTypedId<,>));
            services.AddCustomizedLocalization();
            services.AddHostedService<ChangeNotificationListener>();
            services.AddScoped<ITemplateRenderer, RazorComponentTemplateRenderer>();
            // Vietnamese text stays readable in views, emails and invoices instead of &#x...; entities.
            services.AddWebEncoders(o => o.TextEncoderSettings = new System.Text.Encodings.Web.TextEncoderSettings(System.Text.Unicode.UnicodeRanges.All));

            var dataProtection = services.AddDataProtection().SetApplicationName($"VibeCommerce.{hostKind}");
            var keysPath = ResolvePath(environment, configuration["DataProtection:KeysPath"]);
            if (keysPath != null)
            {
                dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));
            }

            services.ConfigureModules();
            // Notification handlers are registered explicitly by each module's ModuleInitializer, so only
            // the mediator itself is registered here (scanning module assemblies would run handlers twice).
            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(VibeHostingExtensions).Assembly));

            return builder;
        }

        public static IServiceCollection AddVibeDataStore(this IServiceCollection services, IConfiguration configuration, bool development = false)
        {
            var interceptor = new ChangeNotificationInterceptor();
            services.AddDbContextPool<VibeDbContext>(options =>
            {
                options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"), b => b.MigrationsAssembly(MigrationsAssembly));
                options.AddInterceptors(interceptor);
                if (development)
                {
                    options.EnableSensitiveDataLogging();
                }
            });
            return services;
        }

        public static IServiceCollection AddSimplIdentity(this IServiceCollection services)
        {
            services
                .AddIdentity<User, Role>(options =>
                {
                    options.Password.RequireDigit = false;
                    options.Password.RequiredLength = 4;
                    options.Password.RequireNonAlphanumeric = false;
                    options.Password.RequireUppercase = false;
                    options.Password.RequireLowercase = false;
                    options.Password.RequiredUniqueChars = 0;
                    options.ClaimsIdentity.UserNameClaimType = "sub";
                })
                .AddRoleStore<VibeRoleStore>()
                .AddUserStore<VibeUserStore>()
                .AddSignInManager<VibeSignInManager<User>>()
                .AddDefaultTokenProviders();
            return services;
        }

        /// <summary>
        /// Request localization over the enabled languages (see <see cref="LocalizationRuntime"/>).
        /// <paramref name="firstProviders"/> run before the signed-in user's saved language (the storefront puts its
        /// URL language prefix there).
        /// </summary>
        public static WebApplication UseVibeRequestLocalization(this WebApplication app, params Microsoft.AspNetCore.Localization.IRequestCultureProvider[] firstProviders)
        {
            LocalizationRuntime.Reload(app.Services);
            var options = LocalizationRuntime.Options;
            options.RequestCultureProviders.Insert(0, new EfRequestCultureProvider());
            for (var i = firstProviders.Length - 1; i >= 0; i--)
            {
                options.RequestCultureProviders.Insert(0, firstProviders[i]);
            }

            app.UseRequestLocalization(options);
            return app;
        }

        public static WebApplication UseVibeModules(this WebApplication app)
        {
            foreach (var initializer in app.Services.GetServices<IModuleInitializer>())
            {
                initializer.Configure(app, app.Environment);
            }

            return app;
        }

        /// <summary>Serves uploaded media from the shared user-content folder at /user-content.</summary>
        public static WebApplication UseVibeUserContent(this WebApplication app)
        {
            app.UseStaticFiles(new StaticFileOptions
            {
                RequestPath = "/user-content",
                FileProvider = new PhysicalFileProvider(GlobalConfiguration.UserContentPath),
                OnPrepareResponse = context =>
                {
                    context.Context.Response.GetTypedHeaders().CacheControl = new CacheControlHeaderValue
                    {
                        Public = true,
                        MaxAge = TimeSpan.FromDays(30)
                    };
                }
            });
            return app;
        }

        /// <summary>MediaService falls back to /user-content/no-image.png, so the shared folder must contain it.</summary>
        private static void EnsurePlaceholderImage(string userContentPath)
        {
            var target = Path.Combine(userContentPath, "no-image.png");
            if (File.Exists(target))
            {
                return;
            }

            using var source = typeof(VibeHostingExtensions).Assembly.GetManifestResourceStream("no-image.png");
            if (source == null)
            {
                return;
            }

            using var output = File.Create(target);
            source.CopyTo(output);
        }

        private static string ResolvePath(IWebHostEnvironment environment, string configured)
        {
            if (string.IsNullOrWhiteSpace(configured))
            {
                return null;
            }

            return Path.GetFullPath(Path.IsPathRooted(configured) ? configured : Path.Combine(environment.ContentRootPath, configured));
        }
    }
}
