using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Localization;

namespace VibeCommerce.Module.Localization
{
    public class EfStringLocalizer : IStringLocalizer
    {
        private IMemoryCache _resourcesCache;
        private readonly MemoryCacheEntryOptions _cacheEntryOptions = new MemoryCacheEntryOptions().SetAbsoluteExpiration(TimeSpan.FromSeconds(30));
        private readonly IServiceProvider _serviceProvider;

        public EfStringLocalizer(IServiceProvider serviceProvider, IMemoryCache resourcesCache)
        {
            _serviceProvider = serviceProvider;
            _resourcesCache = resourcesCache;
        }

        public LocalizedString this[string name]
        {
            get
            {
                var value = GetString(name);
                return new LocalizedString(name, value ?? name, value == null);
            }
        }

        public LocalizedString this[string name, params object[] arguments]
        {
            get
            {
                var format = GetString(name);
                var value = string.Format(format ?? name, arguments);
                return new LocalizedString(name, value, format == null);
            }
        }

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)
        {
            var culture = CultureInfo.CurrentUICulture.Name;
            var resources = LoadResources(culture);

            return resources.Select(r => new LocalizedString(r.Key, r.Value, true));
        }

        public IStringLocalizer WithCulture(CultureInfo culture)
        {
            CultureInfo.DefaultThreadCurrentCulture = culture;
            return new EfStringLocalizer(_serviceProvider, _resourcesCache);
        }

        private string GetString(string name)
        {
            var culture = CultureInfo.CurrentUICulture.Name;
            var resources = LoadResources(culture);
            var value = resources.FirstOrDefault(r => r.Key == name)?.Value;

            if (value == null)
            {
                RegisterInCatalogue(name);
            }

            return value;
        }

        /// <summary>
        /// A key seen for the first time is added to the catalogue (source-language rows, Value = key) so it shows
        /// up in "Dịch giao diện" as untranslated for every other language. Translations are never invented here.
        /// </summary>
        private void RegisterInCatalogue(string name)
        {
            var catalogue = LoadResources(GlobalConfiguration.SourceCulture);
            if (string.IsNullOrWhiteSpace(name) || name.Length > 450 || catalogue.Any(r => r.Key == name))
            {
                return;
            }

            using var scope = _serviceProvider.CreateScope();
            var resourceRepository = scope.ServiceProvider.GetRequiredService<IRepository<Resource>>();
            if (!resourceRepository.Query().Any(x => x.CultureId == GlobalConfiguration.SourceCulture && x.Key == name))
            {
                var resource = new Resource { CultureId = GlobalConfiguration.SourceCulture, Key = name, Value = name };
                resourceRepository.Add(resource);
                try
                {
                    resourceRepository.SaveChanges();
                }
                catch (Microsoft.EntityFrameworkCore.DbUpdateException)
                {
                    // Another request (or the other host) registered it first: the unique index keeps one row.
                }
            }

            _resourcesCache.Remove(GlobalConfiguration.SourceCulture);
        }

        private IList<Resource> LoadResources(string culture)
        {
            if (!_resourcesCache.TryGetValue(culture, out IList<Resource> resources))
            {
                using (var scope = _serviceProvider.CreateScope())
                {
                    var resourceRepository = scope.ServiceProvider.GetRequiredService<IRepository<Resource>>();
                    resources = resourceRepository.Query().Where(r => r.Culture.Id == culture).ToList();
                }
                
                _resourcesCache.Set(culture, resources, _cacheEntryOptions);
            }

            return resources;
        }
    }
}
