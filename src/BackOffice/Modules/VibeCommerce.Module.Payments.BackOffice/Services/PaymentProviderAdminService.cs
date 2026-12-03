using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Module.Payments.BackOffice.ViewModels;
using VibeCommerce.Module.Payments.Models;

namespace VibeCommerce.Module.Payments.BackOffice.Services;

/// <summary>Payment providers: list, turn on/off, and each gateway's settings (PaymentProvider.AdditionalSettings JSON).</summary>
public interface IPaymentProviderAdminService
{
    Task<IList<PaymentProviderListItem>> GetProviders();

    /// <summary>Turns a provider on or off; false when there is no such provider.</summary>
    Task<bool> SetEnabled(string providerId, bool isEnabled);

    /// <summary>The provider's settings (a new <typeparamref name="TSettings"/> when none are saved); null when there is no such provider.</summary>
    Task<TSettings> GetSettings<TSettings>(string providerId) where TSettings : class, new();

    /// <summary>Saves the provider's settings; false when there is no such provider.</summary>
    Task<bool> SaveSettings<TSettings>(string providerId, TSettings settings);
}

public class PaymentProviderAdminService(IRepositoryWithTypedId<PaymentProvider, string> paymentProviderRepository) : IPaymentProviderAdminService
{
    private readonly IRepositoryWithTypedId<PaymentProvider, string> _paymentProviderRepository = paymentProviderRepository;

    public async Task<IList<PaymentProviderListItem>> GetProviders() =>
        await _paymentProviderRepository.Query()
            .Select(x => new PaymentProviderListItem(x.Id, x.Name, x.IsEnabled, x.ConfigureUrl))
            .ToListAsync();

    public async Task<bool> SetEnabled(string providerId, bool isEnabled)
    {
        var provider = await Find(providerId);
        if (provider == null)
        {
            return false;
        }

        provider.IsEnabled = isEnabled;
        await _paymentProviderRepository.SaveChangesAsync();
        return true;
    }

    public async Task<TSettings> GetSettings<TSettings>(string providerId) where TSettings : class, new()
    {
        var provider = await Find(providerId);
        return provider == null ? null : VibeJson.Deserialize<TSettings>(provider.AdditionalSettings) ?? new TSettings();
    }

    public async Task<bool> SaveSettings<TSettings>(string providerId, TSettings settings)
    {
        var provider = await Find(providerId);
        if (provider == null)
        {
            return false;
        }

        provider.AdditionalSettings = VibeJson.Serialize(settings);
        await _paymentProviderRepository.SaveChangesAsync();
        return true;
    }

    private Task<PaymentProvider> Find(string providerId) => _paymentProviderRepository.Query().FirstOrDefaultAsync(x => x.Id == providerId);
}
