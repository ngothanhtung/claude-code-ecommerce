using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace VibeCommerce.Module.Shipments.Services;

public sealed record GeocodeResult(string DisplayName, double Latitude, double Longitude);

/// <summary>Address → coordinates through a Nominatim-compatible service (OpenStreetMap; setting <c>Maps.GeocoderUrl</c>).</summary>
public interface IGeocoder
{
    bool IsEnabled { get; }

    /// <summary>Places matching a free text (admin address search), best first.</summary>
    Task<IList<GeocodeResult>> Search(string query, string countryCode = "vn", int limit = 5);

    /// <summary>
    /// The point of an address: the full address first, then without the street, then (if allowed) the province alone
    /// (null when nothing is found). Results are cached for a day.
    /// </summary>
    /// <param name="address">The address to find.</param>
    /// <param name="allowProvinceOnly">Fall back to the province when neither the street nor the ward is found.</param>
    Task<GeocodeResult> Locate(CarrierAddress address, bool allowProvinceOnly = true);
}

public class NominatimGeocoder(IHttpClientFactory httpClientFactory, IConfiguration configuration, IMemoryCache cache, ILogger<NominatimGeocoder> logger) : IGeocoder
{
    // Nominatim's usage policy: at most one request per second, with an identifying User-Agent.
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static DateTimeOffset _lastCall = DateTimeOffset.MinValue;

    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly IConfiguration _configuration = configuration;
    private readonly IMemoryCache _cache = cache;
    private readonly ILogger<NominatimGeocoder> _logger = logger;

    private string BaseUrl => ShipmentSettings.Read(_configuration).GeocoderUrl?.TrimEnd('/');

    public bool IsEnabled => !string.IsNullOrWhiteSpace(BaseUrl);

    public async Task<IList<GeocodeResult>> Search(string query, string countryCode = "vn", int limit = 5)
    {
        if (!IsEnabled || string.IsNullOrWhiteSpace(query))
        {
            return [];
        }

        query = query.Trim();
        var key = $"geocode:{countryCode}:{limit}:{query.ToLowerInvariant()}";
        if (_cache.TryGetValue(key, out IList<GeocodeResult> cached))
        {
            return cached;
        }

        var url = $"{BaseUrl}/search?format=jsonv2&limit={limit}&q={Uri.EscapeDataString(query)}"
            + (string.IsNullOrWhiteSpace(countryCode) ? "" : "&countrycodes=" + Uri.EscapeDataString(countryCode));
        var results = await Fetch(url);
        if (results != null)
        {
            _cache.Set(key, results, TimeSpan.FromDays(1));
        }

        return results ?? [];
    }

    public async Task<GeocodeResult> Locate(CarrierAddress address, bool allowProvinceOnly = true)
    {
        if (address == null || !IsEnabled)
        {
            return null;
        }

        var country = string.IsNullOrWhiteSpace(address.CountryId) ? "vn" : address.CountryId.ToLowerInvariant();
        var countryName = string.IsNullOrWhiteSpace(address.CountryName) ? null : address.CountryName;
        string[] attempts =
        [
            string.IsNullOrWhiteSpace(address.Street) ? null : Join(address.Street, address.WardName, address.ProvinceName, countryName),
            string.IsNullOrWhiteSpace(address.WardName) ? null : Join(address.WardName, address.ProvinceName, countryName),
            allowProvinceOnly ? Join(address.ProvinceName, countryName) : null
        ];
        foreach (var attempt in attempts.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct())
        {
            var found = (await Search(attempt, country, 1)).FirstOrDefault();
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    private static string Join(params string[] parts) => string.Join(", ", parts.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()));

    private async Task<IList<GeocodeResult>> Fetch(string url)
    {
        await Gate.WaitAsync();
        try
        {
            var wait = _lastCall.AddMilliseconds(1100) - DateTimeOffset.UtcNow;
            if (wait > TimeSpan.Zero)
            {
                await Task.Delay(wait);
            }

            using var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(10);
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.UserAgent.ParseAdd("VibeCommerce/1.0 (+shipping tracking)");
            request.Headers.AcceptLanguage.ParseAdd("vi,en;q=0.8");
            using var response = await client.SendAsync(request);
            _lastCall = DateTimeOffset.UtcNow;
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Geocoder answered {Status}", (int)response.StatusCode);
                return null;
            }

            var json = JsonNode.Parse(await response.Content.ReadAsStringAsync()) as JsonArray;
            return [.. (json ?? []).OfType<JsonObject>()
                .Select(x => (Name: x["display_name"]?.ToString(), Lat: Number(x["lat"]), Lon: Number(x["lon"])))
                .Where(x => x.Lat != null && x.Lon != null)
                .Select(x => new GeocodeResult(x.Name, x.Lat.Value, x.Lon.Value))];
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            _logger.LogWarning(ex, "Geocoding failed");
            return null;
        }
        finally
        {
            Gate.Release();
        }
    }

    private static double? Number(JsonNode node) =>
        double.TryParse(node?.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;
}
