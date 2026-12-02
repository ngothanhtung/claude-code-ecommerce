using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Localization;

namespace VibeCommerce.Hosting
{
    /// <summary>
    /// The languages a host serves: enabled rows of t_vibecommerce_localization_cultures and the default language (setting
    /// Global.DefaultCultureUI). Loaded at startup and again when languages or settings change
    /// (<see cref="ChangeNotificationListener"/>), so the back-office "Ngôn ngữ" page applies without a restart.
    /// </summary>
    public static class LocalizationRuntime
    {
        private static readonly object Sync = new();
        private static RequestLocalizationOptions _options;

        /// <summary>The options instance given to the request-localization middleware; updated in place by <see cref="Reload"/>.</summary>
        internal static RequestLocalizationOptions Options
        {
            get
            {
                lock (Sync)
                {
                    return _options ??= new RequestLocalizationOptions { FallBackToParentCultures = false, FallBackToParentUICultures = false };
                }
            }
        }

        public static void Reload(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var cultures = scope.ServiceProvider.GetRequiredService<IRepositoryWithTypedId<Culture, string>>()
                .Query().Where(x => x.IsEnabled).OrderBy(x => x.Name).ToList();
            var configured = scope.ServiceProvider.GetRequiredService<IConfiguration>()["Global.DefaultCultureUI"];
            Apply(cultures, configured);
        }

        /// <summary>Publishes <paramref name="enabled"/> and the default language; falls back when the setting names a disabled language.</summary>
        public static void Apply(IList<Culture> enabled, string configuredDefault)
        {
            if (enabled.Count == 0)
            {
                enabled = new List<Culture> { new(GlobalConfiguration.SourceCulture) { Name = "English", IsEnabled = true } };
            }

            var defaultCulture = enabled.FirstOrDefault(c => string.Equals(c.Id, configuredDefault, StringComparison.OrdinalIgnoreCase))?.Id
                ?? enabled.FirstOrDefault(c => c.Id == GlobalConfiguration.SourceCulture)?.Id
                ?? enabled[0].Id;

            // The default language first, then the others by name (switcher and hreflang order).
            var ordered = enabled.OrderBy(c => c.Id == defaultCulture ? 0 : 1).ToList();
            var infos = ordered.Select(c => CultureInfo.GetCultureInfo(c.Id)).ToList();
            lock (Sync)
            {
                GlobalConfiguration.Cultures = ordered;
                GlobalConfiguration.DefaultCulture = defaultCulture;
                var options = Options;
                options.SupportedCultures = infos;
                options.SupportedUICultures = infos;
                options.DefaultRequestCulture = new RequestCulture(defaultCulture);
            }
        }
    }
}
