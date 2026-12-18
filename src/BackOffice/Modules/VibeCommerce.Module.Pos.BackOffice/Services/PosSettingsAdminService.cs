using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Pos.Services;

namespace VibeCommerce.Module.Pos.BackOffice.Services;

/// <summary>The POS settings page: the settings, the banks of the VietQR picker and the URL of the receipt logo.</summary>
public record PosSettingsPage(PosSettings Settings, IReadOnlyList<VietQrBank> Banks, string LogoUrl);

/// <summary>"Bán hàng > Bán tại quầy > Cài đặt": the VietQR receiving account and the receipt texts.</summary>
public interface IPosSettingsAdminService
{
    PosSettingsPage Get();

    /// <summary>Checks and tidies the input (<see cref="PosSettings.Clean"/>), then saves it; every host reloads it.</summary>
    Task<Result<PosSettings>> Save(PosSettings input);
}

public class PosSettingsAdminService(IRepositoryWithTypedId<AppSetting, string> appSettingRepository, IConfiguration configuration, IStorageService storageService) : IPosSettingsAdminService
{
    private readonly IRepositoryWithTypedId<AppSetting, string> _appSettingRepository = appSettingRepository;
    private readonly IConfiguration _configuration = configuration;
    private readonly IStorageService _storageService = storageService;

    public PosSettingsPage Get()
    {
        var settings = PosSettings.Read(_configuration);
        return new(settings, VietQrBanks.All, settings.ReceiptLogo == null ? null : _storageService.GetMediaUrl(settings.ReceiptLogo));
    }

    public async Task<Result<PosSettings>> Save(PosSettings input)
    {
        var cleaned = PosSettings.Clean(input, PosSettings.Read(_configuration));
        if (!cleaned.Success)
        {
            return cleaned;
        }

        var existing = await _appSettingRepository.Query().Where(x => x.Id.StartsWith(PosSettings.Prefix)).ToDictionaryAsync(x => x.Id);
        foreach (var (key, value) in cleaned.Value.ToAppSettings())
        {
            if (existing.TryGetValue(key, out var row))
            {
                row.Value = value;
            }
            else
            {
                _appSettingRepository.Add(new AppSetting(key) { Module = "Pos", IsVisibleInCommonSettingPage = false, Value = value });
            }
        }

        // Saving app settings sends the "settings" notification: the cash register host reloads them too.
        await _appSettingRepository.SaveChangesAsync();
        ((IConfigurationRoot)_configuration).Reload();
        return cleaned;
    }
}
