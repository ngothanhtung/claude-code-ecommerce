using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Module.Shipments.Services;
using VibeCommerce.Module.Shipping.Models;

namespace VibeCommerce.Module.ShippingGhn.Services;

/// <summary>A province or ward of GHN's 2-level catalogue (after the 01/07/2025 reform).</summary>
public sealed record GhnPlace(long Id, string Name);

/// <summary>An address in GHN's terms: canonical names (for orders) and the ward id (for prices).</summary>
public sealed record GhnLocation(GhnPlace Province, GhnPlace Ward, string FullAddress);

/// <summary>Calls GHN's public API (developer.ghn.vn) with the shop's token; errors come back as Vietnamese messages.</summary>
public interface IGhnClient
{
    Task<ShippingProvider> GetProvider();

    Task<GhnSettings> GetSettings();

    Task<Result<JsonNode>> Send(GhnSettings settings, HttpMethod method, string path, object body = null);

    /// <summary>GHN's province and ward for an address (2-level model), cached for 12 hours.</summary>
    Task<Result<GhnLocation>> Locate(GhnSettings settings, CarrierAddress address);
}

public class GhnClient(
    IRepositoryWithTypedId<ShippingProvider, string> providerRepository,
    IHttpClientFactory httpClientFactory,
    IMemoryCache cache,
    ILogger<GhnClient> logger) : IGhnClient
{
    private readonly IRepositoryWithTypedId<ShippingProvider, string> _providerRepository = providerRepository;
    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly IMemoryCache _cache = cache;
    private readonly ILogger<GhnClient> _logger = logger;

    public Task<ShippingProvider> GetProvider() => _providerRepository.Query().FirstOrDefaultAsync(x => x.Id == ShippingCarriers.Ghn);

    public async Task<GhnSettings> GetSettings() => Read(await GetProvider());

    public static GhnSettings Read(ShippingProvider provider)
    {
        try
        {
            return VibeJson.Deserialize<GhnSettings>(provider?.AdditionalSettings) ?? new GhnSettings();
        }
        catch (JsonException)
        {
            return new GhnSettings();
        }
    }

    public async Task<Result<JsonNode>> Send(GhnSettings settings, HttpMethod method, string path, object body = null)
    {
        if (string.IsNullOrWhiteSpace(settings.Token))
        {
            return Result.Fail<JsonNode>("Chưa nhập token API của GHN.");
        }

        try
        {
            using var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(20);
            using var request = new HttpRequestMessage(method, settings.BaseUrl + path);
            request.Headers.TryAddWithoutValidation("Token", settings.Token.Trim());
            if (settings.ShopId > 0)
            {
                request.Headers.TryAddWithoutValidation("ShopId", settings.ShopId.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            if (body != null)
            {
                request.Content = new StringContent(body is JsonNode node ? node.ToJsonString() : JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
            }

            using var response = await client.SendAsync(request);
            var text = await response.Content.ReadAsStringAsync();
            JsonNode json = null;
            try
            {
                json = string.IsNullOrWhiteSpace(text) ? null : JsonNode.Parse(text);
            }
            catch (JsonException)
            {
                // Not JSON (gateway error page): reported below.
            }

            var code = json?["code"]?.GetValueKind() == JsonValueKind.Number ? json["code"].GetValue<int>() : (int)response.StatusCode;
            if (!response.IsSuccessStatusCode || code != 200)
            {
                var message = Error(json) ?? $"GHN trả về lỗi {(int)response.StatusCode}.";
                _logger.LogInformation("GHN {Path} failed: {Status} {Message}", path, (int)response.StatusCode, message);
                return Result.Fail<JsonNode>("GHN: " + message);
            }

            return Result.Ok(json?["data"]);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "GHN {Path} unreachable", path);
            return Result.Fail<JsonNode>("Không kết nối được GHN, vui lòng thử lại.");
        }
    }

    /// <summary>The readable part of a GHN error (the text after the last " - " is the meaningful one).</summary>
    private static string Error(JsonNode json)
    {
        var value = json?["code_message_value"]?.ToString();
        if (!string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        var message = json?["message"]?.ToString();
        if (string.IsNullOrWhiteSpace(message))
        {
            return null;
        }

        var dash = message.LastIndexOf(" - ", StringComparison.Ordinal);
        return dash >= 0 ? message[(dash + 3)..] : message;
    }

    public async Task<Result<GhnLocation>> Locate(GhnSettings settings, CarrierAddress address)
    {
        if (address == null || string.IsNullOrWhiteSpace(address.ProvinceName))
        {
            return Result.Fail<GhnLocation>("Địa chỉ chưa có tỉnh / thành phố.");
        }

        var provinces = await Places(settings, "provinces", "/v3/master-data/province/all?offset=0&limit=200");
        if (!provinces.Success)
        {
            return Result.Fail<GhnLocation>(provinces.Error);
        }

        var province = Match(provinces.Value, address.ProvinceName);
        if (province == null)
        {
            return Result.Fail<GhnLocation>($"GHN không có tỉnh / thành phố \"{address.ProvinceName}\".");
        }

        if (string.IsNullOrWhiteSpace(address.WardName))
        {
            return Result.Fail<GhnLocation>("GHN cần phường / xã của địa chỉ.");
        }

        var wards = await Places(settings, "wards:" + province.Id, $"/v3/master-data/ward/all-by-province-id?province_id={province.Id}&offset=0&limit=200");
        if (!wards.Success)
        {
            return Result.Fail<GhnLocation>(wards.Error);
        }

        var ward = Match(wards.Value, address.WardName);
        if (ward == null)
        {
            return Result.Fail<GhnLocation>($"GHN không có phường / xã \"{address.WardName}\" thuộc {province.Name}.");
        }

        var full = string.Join(", ", new[] { address.Street, ward.Name, province.Name }.Where(x => !string.IsNullOrWhiteSpace(x)));
        return Result.Ok(new GhnLocation(new GhnPlace(province.Id, province.Name), new GhnPlace(ward.Id, ward.Name), full));
    }

    private sealed record Place(long Id, string Name, HashSet<string> Keys);

    private static Place Match(IList<Place> places, string name)
    {
        var key = PlaceNames.Normalize(name);
        return places.FirstOrDefault(x => x.Keys.Contains(key));
    }

    private async Task<Result<IList<Place>>> Places(GhnSettings settings, string kind, string path)
    {
        var cacheKey = $"ghn:{settings.BaseUrl}:{kind}";
        if (_cache.TryGetValue(cacheKey, out IList<Place> cached))
        {
            return Result.Ok(cached);
        }

        var data = await Send(settings, HttpMethod.Get, path);
        if (!data.Success)
        {
            return Result.Fail<IList<Place>>(data.Error);
        }

        IList<Place> places = [.. (data.Value as JsonArray ?? [])
            .OfType<JsonObject>()
            .Where(x => x["status"]?.GetValueKind() != JsonValueKind.Number || x["status"].GetValue<int>() == 1)
            .Select(x =>
            {
                var placeName = x["name"]?.ToString();
                var keys = new HashSet<string>(StringComparer.Ordinal) { PlaceNames.Normalize(placeName) };
                foreach (var alias in (x["extension_names"] as JsonArray ?? []).Select(a => a?.ToString()))
                {
                    keys.Add(PlaceNames.Normalize(alias));
                }

                keys.Remove("");
                return new Place(long.TryParse(x["_id"]?.ToString(), out var id) ? id : 0, placeName, keys);
            })
            .Where(x => x.Id > 0 && !string.IsNullOrWhiteSpace(x.Name))];
        if (places.Count > 0)
        {
            _cache.Set(cacheKey, places, TimeSpan.FromHours(12));
        }

        return Result.Ok(places);
    }
}
