using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Shipments.BackOffice.ViewModels;
using VibeCommerce.Module.Shipments.Services;
using VibeCommerce.Module.Shipping.Models;
using VibeCommerce.Module.ShippingGhn.Services;
using VibeCommerce.Module.ShippingGrab.Services;

namespace VibeCommerce.Module.Shipments.BackOffice.Services;

/// <summary>
/// Connections to GHN and GrabExpress (JSON in their shipping provider rows) and the <c>Shipments.*</c> / <c>Maps.*</c> settings.
/// Secrets (GHN token, Grab client secret) are never sent back: an empty value on save keeps the stored one.
/// </summary>
public interface ICarrierSettingsAdminService
{
    Task<GhnSettingsForm> GetGhn();

    Task<Result> SaveGhn(GhnSettingsForm form);

    /// <summary>Checks the token (with the form's values, stored secret when empty) and lists the shops of the GHN account.</summary>
    Task<Result<CarrierTestResult>> TestGhn(GhnSettingsForm form);

    Task<GrabSettingsForm> GetGrab();

    Task<Result> SaveGrab(GrabSettingsForm form);

    Task<Result<CarrierTestResult>> TestGrab(GrabSettingsForm form);

    ShipmentSettings GetShipmentSettings();

    Task<Result> SaveShipmentSettings(ShipmentSettings settings);
}

public class CarrierSettingsAdminService(
    IRepositoryWithTypedId<ShippingProvider, string> providerRepository,
    IRepositoryWithTypedId<AppSetting, string> appSettingRepository,
    IGhnClient ghn,
    IGrabClient grab,
    IConfiguration configuration) : ICarrierSettingsAdminService
{
    private static readonly int[] DeliveredStatuses = [50, 60, 70];
    private static readonly string[] GhnNotes = ["KHONGCHOXEMHANG", "CHOXEMHANGKHONGTHU", "CHOTHUHANG"];

    private readonly IRepositoryWithTypedId<ShippingProvider, string> _providerRepository = providerRepository;
    private readonly IRepositoryWithTypedId<AppSetting, string> _appSettingRepository = appSettingRepository;
    private readonly IGhnClient _ghn = ghn;
    private readonly IGrabClient _grab = grab;
    private readonly IConfiguration _configuration = configuration;

    public async Task<GhnSettingsForm> GetGhn()
    {
        var provider = await _ghn.GetProvider();
        var s = GhnClient.Read(provider);
        return new GhnSettingsForm
        {
            HasToken = !string.IsNullOrWhiteSpace(s.Token),
            ShopId = s.ShopId,
            IsSandbox = s.IsSandbox,
            ApiBaseUrl = s.ApiBaseUrl,
            RequiredNote = s.RequiredNote,
            PaymentTypeId = s.PaymentTypeId,
            DeclareValue = s.DeclareValue,
            OfferAtCheckout = s.OfferAtCheckout,
            CheckoutName = s.CheckoutName,
            IsEnabled = provider?.IsEnabled == true,
            WebhookUrl = string.IsNullOrWhiteSpace(s.WebhookToken) ? null : WebhookUrl("ghn") + "?token=" + Uri.EscapeDataString(s.WebhookToken)
        };
    }

    public async Task<Result> SaveGhn(GhnSettingsForm form)
    {
        var provider = await _ghn.GetProvider();
        if (provider == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        var stored = GhnClient.Read(provider);
        var settings = ToGhn(form, stored);
        var problem = CheckUrl(settings.ApiBaseUrl);
        if (problem != null)
        {
            return Result.Fail(problem);
        }

        if (!GhnNotes.Contains(settings.RequiredNote))
        {
            return Result.Fail("Ghi chú bắt buộc của GHN không hợp lệ.");
        }

        if (settings.PaymentTypeId is not (1 or 2))
        {
            return Result.Fail("Bên trả phí không hợp lệ.");
        }

        if (form.IsEnabled && !settings.IsConfigured)
        {
            return Result.Fail("Nhập token và Shop ID trước khi bật GHN.");
        }

        settings.WebhookToken = string.IsNullOrWhiteSpace(stored.WebhookToken) ? NewSecret() : stored.WebhookToken;
        provider.AdditionalSettings = VibeJson.Serialize(settings);
        provider.IsEnabled = form.IsEnabled;
        await _providerRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result<CarrierTestResult>> TestGhn(GhnSettingsForm form)
    {
        var settings = ToGhn(form, GhnClient.Read(await _ghn.GetProvider()));
        var problem = CheckUrl(settings.ApiBaseUrl);
        if (problem != null)
        {
            return Result.Fail<CarrierTestResult>(problem);
        }

        var shops = await _ghn.Send(settings, HttpMethod.Post, "/v2/shop/all", new { offset = 0, limit = 200, client_phone = "" });
        if (!shops.Success)
        {
            return Result.Fail<CarrierTestResult>(shops.Error);
        }

        var list = (shops.Value?["shops"]?.AsArray() ?? [])
            .Where(x => x?["_id"] != null)
            .Select(x => new GhnShop(
                long.TryParse(x["_id"]!.ToString(), out var id) ? id : 0,
                x["name"]?.ToString(),
                x["phone"]?.ToString(),
                x["address"]?.ToString()))
            .Where(x => x.Id > 0)
            .ToList();
        string message;
        if (list.Count == 0)
        {
            message = "Kết nối được GHN nhưng tài khoản chưa có cửa hàng nào.";
        }
        else if (settings.ShopId > 0 && list.All(x => x.Id != settings.ShopId))
        {
            message = $"Kết nối được GHN, nhưng Shop ID {settings.ShopId} không thuộc tài khoản này: chọn một cửa hàng bên dưới.";
        }
        else
        {
            message = settings.ShopId > 0 ? "Kết nối GHN thành công." : "Kết nối GHN thành công: chọn cửa hàng gửi hàng.";
        }

        return Result.Ok(new CarrierTestResult(message, list));
    }

    public async Task<GrabSettingsForm> GetGrab()
    {
        var provider = await _grab.GetProvider();
        var s = GrabClient.Read(provider);
        return new GrabSettingsForm
        {
            ClientId = s.ClientId,
            HasClientSecret = !string.IsNullOrWhiteSpace(s.ClientSecret),
            IsSandbox = s.IsSandbox,
            ApiBaseUrl = s.ApiBaseUrl,
            TokenUrl = s.TokenUrl,
            ServiceType = s.ServiceType,
            VehicleType = s.VehicleType,
            PaymentMethod = s.PaymentMethod,
            SenderName = s.SenderName,
            SenderPhone = s.SenderPhone,
            SenderEmail = s.SenderEmail,
            OfferAtCheckout = s.OfferAtCheckout,
            CheckoutName = s.CheckoutName,
            WebhookSecret = s.WebhookSecret,
            IsEnabled = provider?.IsEnabled == true,
            WebhookUrl = WebhookUrl("grabexpress")
        };
    }

    public async Task<Result> SaveGrab(GrabSettingsForm form)
    {
        var provider = await _grab.GetProvider();
        if (provider == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        var settings = ToGrab(form, GrabClient.Read(provider));
        var problem = CheckUrl(settings.ApiBaseUrl) ?? CheckUrl(settings.TokenUrl);
        if (problem != null)
        {
            return Result.Fail(problem);
        }

        if (settings.ServiceType is not ("INSTANT" or "SAME_DAY" or "BULK"))
        {
            return Result.Fail("Loại dịch vụ Grab không hợp lệ.");
        }

        if (settings.PaymentMethod is not ("CASHLESS" or "CASH"))
        {
            return Result.Fail("Cách trả phí Grab không hợp lệ.");
        }

        if (form.IsEnabled && !settings.IsConfigured)
        {
            return Result.Fail("Nhập Client ID và Client secret trước khi bật GrabExpress.");
        }

        settings.WebhookSecret = string.IsNullOrWhiteSpace(settings.WebhookSecret) ? NewSecret() : settings.WebhookSecret;
        provider.AdditionalSettings = VibeJson.Serialize(settings);
        provider.IsEnabled = form.IsEnabled;
        await _providerRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result<CarrierTestResult>> TestGrab(GrabSettingsForm form)
    {
        var settings = ToGrab(form, GrabClient.Read(await _grab.GetProvider()));
        var problem = CheckUrl(settings.ApiBaseUrl) ?? CheckUrl(settings.TokenUrl);
        if (problem != null)
        {
            return Result.Fail<CarrierTestResult>(problem);
        }

        var tested = await _grab.TestCredentials(settings);
        return tested.Success
            ? Result.Ok(new CarrierTestResult("Kết nối GrabExpress thành công.", []))
            : Result.Fail<CarrierTestResult>(tested.Error);
    }

    public ShipmentSettings GetShipmentSettings() => ShipmentSettings.Read(_configuration);

    public async Task<Result> SaveShipmentSettings(ShipmentSettings settings)
    {
        if (!DeliveredStatuses.Contains(settings.DeliveredOrderStatus))
        {
            return Result.Fail("Trạng thái đơn khi giao xong không hợp lệ.");
        }

        if (settings.DefaultWeight is < 1 or > 1_000_000 || settings.DefaultLength is < 1 or > 1000
            || settings.DefaultWidth is < 1 or > 1000 || settings.DefaultHeight is < 1 or > 1000)
        {
            return Result.Fail("Khối lượng / kích thước mặc định không hợp lệ.");
        }

        if (settings.SyncMinutes is < 5 or > 1440)
        {
            return Result.Fail("Chu kỳ đồng bộ phải từ 5 đến 1440 phút.");
        }

        if (settings.LiveSyncSeconds is < 15 or > 600)
        {
            return Result.Fail("Chu kỳ cập nhật khi đang giao phải từ 15 đến 600 giây.");
        }

        settings.MapTileUrl = string.IsNullOrWhiteSpace(settings.MapTileUrl) ? ShipmentSettings.OpenStreetMapTiles : settings.MapTileUrl.Trim();
        if (!settings.MapTileUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || !settings.MapTileUrl.Contains("{z}", StringComparison.Ordinal) || !settings.MapTileUrl.Contains("{x}", StringComparison.Ordinal)
            || !settings.MapTileUrl.Contains("{y}", StringComparison.Ordinal))
        {
            return Result.Fail("Địa chỉ lớp bản đồ phải là https và có {z}, {x}, {y}.");
        }

        settings.MapAttribution = settings.MapAttribution?.Trim() ?? "";
        settings.GeocoderUrl = settings.GeocoderUrl?.Trim() ?? "";
        if (settings.GeocoderUrl.Length > 0 && CheckUrl(settings.GeocoderUrl) != null)
        {
            return Result.Fail("Địa chỉ dịch vụ tìm địa điểm phải là http(s).");
        }

        var values = settings.ToAppSettings();
        var keys = values.Keys.ToList();
        var existing = await _appSettingRepository.Query().Where(x => keys.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        foreach (var (key, value) in values)
        {
            if (existing.TryGetValue(key, out var row))
            {
                row.Value = value;
            }
            else
            {
                _appSettingRepository.Add(new AppSetting(key) { Module = "Shipments", IsVisibleInCommonSettingPage = false, Value = value });
            }
        }

        await _appSettingRepository.SaveChangesAsync();
        ((IConfigurationRoot)_configuration).Reload();
        return Result.Ok();
    }

    private static GhnSettings ToGhn(GhnSettingsForm form, GhnSettings stored) => new()
    {
        Token = string.IsNullOrWhiteSpace(form.Token) ? stored.Token : form.Token.Trim(),
        ShopId = Math.Max(0, form.ShopId),
        IsSandbox = form.IsSandbox,
        ApiBaseUrl = Trim(form.ApiBaseUrl),
        RequiredNote = string.IsNullOrWhiteSpace(form.RequiredNote) ? stored.RequiredNote : form.RequiredNote.Trim().ToUpperInvariant(),
        PaymentTypeId = form.PaymentTypeId,
        DeclareValue = form.DeclareValue,
        OfferAtCheckout = form.OfferAtCheckout,
        CheckoutName = Trim(form.CheckoutName) ?? stored.CheckoutName,
        WebhookToken = stored.WebhookToken
    };

    private static GrabSettings ToGrab(GrabSettingsForm form, GrabSettings stored) => new()
    {
        ClientId = Trim(form.ClientId),
        ClientSecret = string.IsNullOrWhiteSpace(form.ClientSecret) ? stored.ClientSecret : form.ClientSecret.Trim(),
        IsSandbox = form.IsSandbox,
        ApiBaseUrl = Trim(form.ApiBaseUrl),
        TokenUrl = Trim(form.TokenUrl),
        ServiceType = Trim(form.ServiceType)?.ToUpperInvariant() ?? stored.ServiceType,
        VehicleType = Trim(form.VehicleType)?.ToUpperInvariant() ?? stored.VehicleType,
        PaymentMethod = Trim(form.PaymentMethod)?.ToUpperInvariant() ?? stored.PaymentMethod,
        SenderName = Trim(form.SenderName),
        SenderPhone = Trim(form.SenderPhone),
        SenderEmail = Trim(form.SenderEmail),
        OfferAtCheckout = form.OfferAtCheckout,
        CheckoutName = Trim(form.CheckoutName) ?? stored.CheckoutName,
        WebhookSecret = Trim(form.WebhookSecret) ?? stored.WebhookSecret
    };

    /// <summary>Carriers call the storefront (public), like payment gateways.</summary>
    private string WebhookUrl(string carrier) =>
        $"{(_configuration["FrontStore:BaseUrl"] ?? "").TrimEnd('/')}/shipping/webhooks/{carrier}";

    private static string CheckUrl(string url) =>
        string.IsNullOrWhiteSpace(url) || ShipmentTrackingService.IsHttpUrl(url) ? null : "Địa chỉ API phải là http(s) đầy đủ.";

    private static string Trim(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string NewSecret() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(24));
}
