using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Shipping.BackOffice.ViewModels;
using VibeCommerce.Module.Shipping.Models;

namespace VibeCommerce.Module.Shipping.BackOffice.Services;

public interface IShippingProviderAdminService
{
    Task<IList<ShippingProviderListItem>> GetProviders();

    /// <summary>Turns a provider on or off; false when there is no such provider.</summary>
    Task<bool> SetEnabled(string providerId, bool isEnabled);
}

public class ShippingProviderAdminService(IRepositoryWithTypedId<ShippingProvider, string> shippingProviderRepository) : IShippingProviderAdminService
{
    private readonly IRepositoryWithTypedId<ShippingProvider, string> _shippingProviderRepository = shippingProviderRepository;

    public async Task<IList<ShippingProviderListItem>> GetProviders() =>
        await _shippingProviderRepository.Query()
            .Select(x => new ShippingProviderListItem(x.Id, x.Name, x.IsEnabled, x.ConfigureUrl))
            .ToListAsync();

    public async Task<bool> SetEnabled(string providerId, bool isEnabled)
    {
        var provider = await _shippingProviderRepository.Query().FirstOrDefaultAsync(x => x.Id == providerId);
        if (provider == null)
        {
            return false;
        }

        provider.IsEnabled = isEnabled;
        await _shippingProviderRepository.SaveChangesAsync();
        return true;
    }
}
