using System;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Localization;

namespace VibeCommerce.Module.Localization;

public class EfStringLocalizerFactory(IServiceProvider serviceProvider, IMemoryCache resourcesCache) : IStringLocalizerFactory
{
    private IMemoryCache _resourcesCache = resourcesCache;
    private readonly IServiceProvider _serviceProvider = serviceProvider;

    public IStringLocalizer Create(Type resourceSource)
    {
        return new EfStringLocalizer(_serviceProvider, _resourcesCache);
    }

    public IStringLocalizer Create(string baseName, string location)
    {
        return new EfStringLocalizer(_serviceProvider, _resourcesCache);
    }
}