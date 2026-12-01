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
using SimplCommerce.Infrastructure;
using SimplCommerce.Infrastructure.Data;
using SimplCommerce.Infrastructure.Localization;
using SimplCommerce.Infrastructure.Modules;
using SimplCommerce.Infrastructure.Templates;
using SimplCommerce.Module.Core.Data;
using SimplCommerce.Module.Core.Extensions;
using SimplCommerce.Module.Core.Models;
using SimplCommerce.Module.Localization;
using SimplCommerce.Module.Localization.Extensions;

namespace SimplCommerce.Hosting
{
    public static class SimplHostingExtensions
    {
        public const string MigrationsAssembly = "SimplCommerce.Migrations";

        /// <summary>
        /// Registers everything both hosts share. The host adds its own web stack (MVC + views for the
        /// storefront, API controllers for the back office) and its own authentication cookie.
        /// </summary>
        public static WebApplicationBuilder AddSimplCommerce(this WebApplicationBuilder builder, ModuleKind hostKind)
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
            services.AddSimplDataStore(configuration, environment.IsDevelopment());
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

            var dataProtection = services.AddDataProtection().SetApplicationName($"SimplCommerce.{hostKind}");
            var keysPath = ResolvePath(environment, configuration["DataProtection:KeysPath"]);
            if (keysPath != null)
            {
                dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));
            }

            services.ConfigureModules();
            // Notification handlers are registered explicitly by each module's ModuleInitializer, so only
            // the mediator itself is registered here (scanning module assemblies would run handlers twice).
            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(SimplHostingExtensions).Assembly));

            return builder;
        }

        public static IServiceCollection AddSimplDataStore(this IServiceCollection services, IConfiguration configuration, bool development = false)
        {
            var interceptor = new ChangeNotificationInterceptor();
            services.AddDbContextPool<SimplDbContext>(options =>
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
                .AddRoleStore<SimplRoleStore>()
                .AddUserStore<SimplUserStore>()
                .AddSignInManager<SimplSignInManager<User>>()
                .AddDefaultTokenProviders();
            return services;
        }

        /// <summary>Request localization (cultures from Localization_Culture) and module Configure hooks.</summary>
        public static WebApplication UseSimplRequestLocalization(this WebApplication app)
        {
            string defaultCultureUi;
            using (var scope = app.Services.CreateScope())
            {
                var cultureRepository = scope.ServiceProvider.GetRequiredService<IRepositoryWithTypedId<Culture, string>>();
                GlobalConfiguration.Cultures = cultureRepository.Query().ToList();
                defaultCultureUi = scope.ServiceProvider.GetRequiredService<IConfiguration>()["Global.DefaultCultureUI"];
            }

            var supportedCultures = GlobalConfiguration.Cultures.Select(c => c.Id).ToArray();
            app.UseRequestLocalization(options => options
                .AddSupportedCultures(supportedCultures)
                .AddSupportedUICultures(supportedCultures)
                .SetDefaultCulture(defaultCultureUi ?? GlobalConfiguration.DefaultCulture)
                .RequestCultureProviders.Insert(0, new EfRequestCultureProvider()));
            return app;
        }

        public static WebApplication UseSimplModules(this WebApplication app)
        {
            foreach (var initializer in app.Services.GetServices<IModuleInitializer>())
            {
                initializer.Configure(app, app.Environment);
            }

            return app;
        }

        /// <summary>Serves uploaded media from the shared user-content folder at /user-content.</summary>
        public static WebApplication UseSimplUserContent(this WebApplication app)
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

            using var source = typeof(SimplHostingExtensions).Assembly.GetManifestResourceStream("no-image.png");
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
