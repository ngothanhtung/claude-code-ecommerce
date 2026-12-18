extern alias migrator;

using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Core.Data;
using Xunit;

namespace VibeCommerce.IntegrationTests;

/// <summary>
/// The cash register host on a fresh PostgreSQL in a container: migrated and seeded like the migrator does, then started
/// in the "Testing" environment (no user secrets, so the developer's database is never used).
/// </summary>
public class PosApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("vibe_test")
        .Build();

    private readonly string _dataPath = Path.Combine(Path.GetTempPath(), "vibe-it-" + Guid.NewGuid().ToString("N"));

    public string ConnectionString => _postgres.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        // The host reads these while it builds (before WebApplicationFactory settings apply), so pass them as environment.
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", ConnectionString);
        Environment.SetEnvironmentVariable("Storage__LocalPath", Path.Combine(_dataPath, "user-content"));
        Environment.SetEnvironmentVariable("DataProtection__KeysPath", Path.Combine(_dataPath, "keys"));

        // Same steps as the migrator: migrations, then the reference data (locations, UI strings, cash register data).
        using (var db = new migrator::VibeCommerce.Migrations.MigrationVibeDbContextFactory().CreateDbContext([]))
        {
            await db.Database.MigrateAsync();
            VibeCommerce.Module.Core.Data.LocationSeed.Apply(db);
            VibeCommerce.Module.Localization.LocalizationSeed.Apply(db);
            VibeCommerce.Module.Pos.Data.PosSeed.Apply(db);
        }

        // The migration factory registered every Core module; the host loads its own list from modules.json.
        GlobalConfiguration.Modules.Clear();
        _ = Server;
    }

    /// <summary>Test clients pick their client IP with this header (rate limits are per IP; TestServer has none).</summary>
    public const string ClientIpHeader = "X-Test-Client-Ip";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services => services.AddSingleton<IStartupFilter, ClientIpStartupFilter>());
    }

    /// <summary>A client with its own IP address (so its rate limits are its own).</summary>
    public HttpClient CreateClientWithIp(string ip = null)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        client.DefaultRequestHeaders.Add(ClientIpHeader, ip ?? $"10.{Random.Shared.Next(256)}.{Random.Shared.Next(256)}.{Random.Shared.Next(1, 255)}");
        return client;
    }

    private sealed class ClientIpStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                if (IPAddress.TryParse(context.Request.Headers[ClientIpHeader], out var ip))
                {
                    context.Connection.RemoteIpAddress = ip;
                }

                return nextMiddleware(context);
            });
            next(app);
        };
    }

    /// <summary>Runs <paramref name="action"/> with services of a new request scope.</summary>
    public async Task InScope(Func<IServiceProvider, Task> action)
    {
        using var scope = Services.CreateScope();
        await action(scope.ServiceProvider);
    }

    public async Task<T> InScope<T>(Func<IServiceProvider, Task<T>> action)
    {
        using var scope = Services.CreateScope();
        return await action(scope.ServiceProvider);
    }

    public VibeDbContext NewDbContext(IServiceProvider services) => services.GetRequiredService<VibeDbContext>();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
        try
        {
            Directory.Delete(_dataPath, recursive: true);
        }
        catch (IOException)
        {
        }
    }
}

[CollectionDefinition(Name)]
public class PosCollection : ICollectionFixture<PosApiFactory>
{
    public const string Name = "pos";
}
