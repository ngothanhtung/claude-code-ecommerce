using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SimplCommerce.Hosting;
using SimplCommerce.Infrastructure;
using SimplCommerce.Infrastructure.Modules;
using SimplCommerce.Module.Core.Data;

namespace SimplCommerce.Migrations
{
    /// <summary>
    /// Builds SimplDbContext with every Core module (the same entity set the hosts load), for
    /// <c>dotnet ef</c> and for <see cref="Program"/>.
    /// </summary>
    public class MigrationSimplDbContextFactory : IDesignTimeDbContextFactory<SimplDbContext>
    {
        public SimplDbContext CreateDbContext(string[] args)
        {
            var configuration = BuildConfiguration();
            if (GlobalConfiguration.Modules.Count == 0)
            {
                foreach (var assembly in CoreModuleAssemblies())
                {
                    GlobalConfiguration.Modules.Add(new ModuleInfo
                    {
                        Id = assembly.GetName().Name,
                        Assembly = assembly,
                        IsBundledWithHost = true,
                        Version = assembly.GetName().Version
                    });
                }
            }

            var services = new ServiceCollection();
            services.AddSimplDataStore(configuration);
            return services.BuildServiceProvider().GetRequiredService<SimplDbContext>();
        }

        internal static IConfiguration BuildConfiguration()
        {
            var basePath = AppContext.BaseDirectory;
            var environmentName = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
                ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
            return new ConfigurationBuilder()
                .SetBasePath(basePath)
                .AddJsonFile("appsettings.json", optional: true)
                .AddJsonFile($"appsettings.{environmentName}.json", optional: true)
                .AddUserSecrets(typeof(MigrationSimplDbContextFactory).Assembly, optional: true)
                .AddEnvironmentVariables()
                .Build();
        }

        /// <summary>Every referenced SimplCommerce.Module.* assembly that is a Core module.</summary>
        private static Assembly[] CoreModuleAssemblies()
        {
            var folder = AppContext.BaseDirectory;
            return Directory.GetFiles(folder, "SimplCommerce.Module.*.dll")
                .Select(path => Assembly.Load(new AssemblyName(Path.GetFileNameWithoutExtension(path))))
                .Where(a => !a.GetName().Name.EndsWith(".BackOffice") && !a.GetName().Name.EndsWith(".FrontStore"))
                .OrderBy(a => a.GetName().Name)
                .ToArray();
        }
    }
}
