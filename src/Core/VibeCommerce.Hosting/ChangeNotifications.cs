using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using VibeCommerce.Infrastructure.Localization;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Hosting
{
    /// <summary>
    /// BackOfficeHost and FrontStoreWeb are separate processes with their own in-memory state
    /// (configuration loaded from t_vibecommerce_core_app_settings, cached UI strings and content translations).
    /// When a save touches that data, <see cref="ChangeNotificationInterceptor"/> sends a PostgreSQL
    /// NOTIFY and <see cref="ChangeNotificationListener"/> in every host reloads what is affected.
    /// </summary>
    public static class ChangeTopics
    {
        public const string Channel = "vibe_changes";
        public const string Settings = "settings";
        public const string Localization = "localization";

        internal static string For(Type entityType)
        {
            if (entityType == typeof(AppSetting))
            {
                return Settings;
            }

            if (entityType == typeof(Resource) || entityType == typeof(Culture) || entityType == typeof(LocalizedContentProperty))
            {
                return Localization;
            }

            return null;
        }
    }

    public sealed class ChangeNotificationInterceptor : SaveChangesInterceptor
    {
        private readonly ConditionalWeakTable<DbContext, HashSet<string>> _pending = new();

        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            Capture(eventData.Context);
            return result;
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Capture(eventData.Context);
            return ValueTask.FromResult(result);
        }

        public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
        {
            foreach (var topic in Take(eventData.Context))
            {
                eventData.Context.Database.ExecuteSqlRaw("SELECT pg_notify({0}, {1})", ChangeTopics.Channel, topic);
            }

            return result;
        }

        public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
        {
            foreach (var topic in Take(eventData.Context))
            {
                await eventData.Context.Database.ExecuteSqlRawAsync("SELECT pg_notify({0}, {1})", new object[] { ChangeTopics.Channel, topic }, cancellationToken);
            }

            return result;
        }

        public override void SaveChangesFailed(DbContextErrorEventData eventData) => Take(eventData.Context);

        private void Capture(DbContext context)
        {
            if (context == null || !context.Database.IsNpgsql())
            {
                return;
            }

            var topics = context.ChangeTracker.Entries()
                .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
                .Select(e => ChangeTopics.For(e.Metadata.ClrType))
                .Where(t => t != null)
                .ToHashSet();
            if (topics.Count > 0)
            {
                _pending.AddOrUpdate(context, topics);
            }
        }

        private IEnumerable<string> Take(DbContext context)
        {
            if (context != null && _pending.TryGetValue(context, out var topics))
            {
                _pending.Remove(context);
                return topics;
            }

            return Array.Empty<string>();
        }
    }

    public sealed class ChangeNotificationListener : BackgroundService
    {
        private readonly IConfiguration _configuration;
        private readonly IMemoryCache _memoryCache;
        private readonly IServiceProvider _services;
        private readonly ILogger<ChangeNotificationListener> _logger;

        public ChangeNotificationListener(IConfiguration configuration, IMemoryCache memoryCache, IServiceProvider services, ILogger<ChangeNotificationListener> logger)
        {
            _configuration = configuration;
            _memoryCache = memoryCache;
            _services = services;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var connectionString = _configuration.GetConnectionString("DefaultConnection");
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await using var connection = new NpgsqlConnection(connectionString);
                    await connection.OpenAsync(stoppingToken);
                    connection.Notification += (_, e) => Handle(e.Payload);
                    await using (var listen = new NpgsqlCommand($"LISTEN {ChangeTopics.Channel}", connection))
                    {
                        await listen.ExecuteNonQueryAsync(stoppingToken);
                    }

                    _logger.LogInformation("Listening for configuration changes on channel {Channel}", ChangeTopics.Channel);
                    while (!stoppingToken.IsCancellationRequested)
                    {
                        await connection.WaitAsync(stoppingToken);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Change notification listener failed; retrying in 10 seconds");
                    await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
                }
            }
        }

        private void Handle(string topic)
        {
            _logger.LogInformation("Change notification received: {Topic}", topic);
            switch (topic)
            {
                case ChangeTopics.Settings:
                    (_configuration as IConfigurationRoot)?.Reload();
                    ReloadLanguages(); // the default language is a setting
                    break;
                case ChangeTopics.Localization:
                    (_memoryCache as MemoryCache)?.Clear();
                    ReloadLanguages();
                    break;
            }
        }

        private void ReloadLanguages()
        {
            try
            {
                LocalizationRuntime.Reload(_services);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not reload the languages");
            }
        }
    }
}
