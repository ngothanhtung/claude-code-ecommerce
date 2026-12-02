using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Localization;

namespace VibeCommerce.Module.Localization
{
    /// <summary>
    /// Loads the UI strings shipped with the code into t_vibecommerce_localization_resources:
    /// the key catalogue (one <see cref="GlobalConfiguration.SourceCulture"/> row per key, Value = key) and the
    /// bundled translations (embedded Resources/{culture}.json) for the languages that exist in t_vibecommerce_localization_cultures.
    /// Only missing rows are added, so translations edited in the back office are kept. Run by the migrator.
    /// </summary>
    public static class LocalizationSeed
    {
        private const string ResourcePrefix = "VibeCommerce.Module.Localization.Resources.";

        /// <summary>Bundled translations by culture id (key = English string used in code).</summary>
        public static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> LoadBundled()
        {
            var assembly = typeof(LocalizationSeed).Assembly;
            var packs = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var name in assembly.GetManifestResourceNames().Where(n => n.StartsWith(ResourcePrefix, StringComparison.Ordinal) && n.EndsWith(".json", StringComparison.Ordinal)))
            {
                var culture = name[ResourcePrefix.Length..^".json".Length];
                using var stream = assembly.GetManifestResourceStream(name)!;
                packs[culture] = JsonSerializer.Deserialize<Dictionary<string, string>>(stream)!;
            }

            return packs;
        }

        /// <summary>Adds missing catalogue rows and bundled translations; returns how many rows were added.</summary>
        public static int Apply(DbContext db)
        {
            var packs = LoadBundled();
            var cultures = db.Set<Culture>().Select(x => x.Id).ToList().ToHashSet(StringComparer.OrdinalIgnoreCase);
            var existing = db.Set<Resource>().Select(x => new { x.CultureId, x.Key }).ToList()
                .Select(x => (x.CultureId, x.Key)).ToHashSet();

            var added = 0;
            void Add(string cultureId, string key, string value)
            {
                if (existing.Add((cultureId, key)))
                {
                    db.Set<Resource>().Add(new Resource { CultureId = cultureId, Key = key, Value = value });
                    added++;
                }
            }

            if (cultures.Contains(GlobalConfiguration.SourceCulture))
            {
                foreach (var key in packs.Values.SelectMany(p => p.Keys).Distinct(StringComparer.Ordinal))
                {
                    Add(GlobalConfiguration.SourceCulture, key, key);
                }
            }

            foreach (var (culture, strings) in packs)
            {
                var cultureId = cultures.FirstOrDefault(c => string.Equals(c, culture, StringComparison.OrdinalIgnoreCase));
                if (cultureId == null || string.Equals(cultureId, GlobalConfiguration.SourceCulture, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                foreach (var (key, value) in strings)
                {
                    Add(cultureId, key, value);
                }
            }

            if (added > 0)
            {
                db.SaveChanges();
            }

            return added;
        }
    }
}
