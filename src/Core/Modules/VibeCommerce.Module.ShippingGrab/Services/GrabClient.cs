using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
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

namespace VibeCommerce.Module.ShippingGrab.Services;

/// <summary>Calls the GrabExpress partner API with an OAuth 2.0 client-credentials token (kept until it expires).</summary>
public interface IGrabClient
{
    Task<ShippingProvider> GetProvider();

    Task<GrabSettings> GetSettings();

    /// <summary>Sends a request to <c>{base}{path}</c>; the JSON answer (null for 204), or a Vietnamese error.</summary>
    Task<Result<JsonNode>> Send(GrabSettings settings, HttpMethod method, string path, JsonNode body = null);

    /// <summary>Asks for a new access token (checks the client id / secret).</summary>
    Task<Result> TestCredentials(GrabSettings settings);
}

public class GrabClient(
    IRepositoryWithTypedId<ShippingProvider, string> providerRepository,
    IHttpClientFactory httpClientFactory,
    IMemoryCache cache,
    ILogger<GrabClient> logger) : IGrabClient
{
    private readonly IRepositoryWithTypedId<ShippingProvider, string> _providerRepository = providerRepository;
    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly IMemoryCache _cache = cache;
    private readonly ILogger<GrabClient> _logger = logger;

    public Task<ShippingProvider> GetProvider() => _providerRepository.Query().FirstOrDefaultAsync(x => x.Id == ShippingCarriers.Grab);

    public async Task<GrabSettings> GetSettings() => Read(await GetProvider());

    public static GrabSettings Read(ShippingProvider provider)
    {
        try
        {
            return VibeJson.Deserialize<GrabSettings>(provider?.AdditionalSettings) ?? new GrabSettings();
        }
        catch (JsonException)
        {
            return new GrabSettings();
        }
    }

    public async Task<Result<JsonNode>> Send(GrabSettings settings, HttpMethod method, string path, JsonNode body = null)
    {
        if (!settings.IsConfigured)
        {
            return Result.Fail<JsonNode>("Chưa nhập Client ID và Client secret của GrabExpress.");
        }

        try
        {
            for (var attempt = 0; ; attempt++)
            {
                var token = await Token(settings, renew: attempt > 0);
                if (!token.Success)
                {
                    return Result.Fail<JsonNode>(token.Error);
                }

                using var client = _httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(20);
                using var request = new HttpRequestMessage(method, settings.BaseUrl + path);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Value);
                request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };
                if (body != null)
                {
                    request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
                }

                using var response = await client.SendAsync(request);
                if (response.StatusCode == HttpStatusCode.Unauthorized && attempt == 0)
                {
                    continue;
                }

                var text = await response.Content.ReadAsStringAsync();
                JsonNode json = null;
                try
                {
                    json = string.IsNullOrWhiteSpace(text) ? null : JsonNode.Parse(text);
                }
                catch (JsonException)
                {
                    // Not JSON: reported with the status code.
                }

                if (!response.IsSuccessStatusCode)
                {
                    var message = json?["message"]?.ToString() ?? json?["arg"]?.ToString() ?? json?["error"]?.ToString();
                    _logger.LogInformation("GrabExpress {Path} failed: {Status} {Message}", path, (int)response.StatusCode, message);
                    return Result.Fail<JsonNode>($"GrabExpress: {message ?? "lỗi " + (int)response.StatusCode}");
                }

                return Result.Ok(json);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "GrabExpress {Path} unreachable", path);
            return Result.Fail<JsonNode>("Không kết nối được GrabExpress, vui lòng thử lại.");
        }
    }

    public async Task<Result> TestCredentials(GrabSettings settings)
    {
        if (!settings.IsConfigured)
        {
            return Result.Fail("Chưa nhập Client ID và Client secret của GrabExpress.");
        }

        try
        {
            var token = await Token(settings, renew: true);
            return token.Success ? Result.Ok() : Result.Fail(token.Error);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "GrabExpress token endpoint unreachable");
            return Result.Fail("Không kết nối được GrabExpress, vui lòng thử lại.");
        }
    }

    private async Task<Result<string>> Token(GrabSettings settings, bool renew)
    {
        var key = $"grab-token:{settings.TokenEndpoint}:{settings.ClientId}";
        if (!renew && _cache.TryGetValue(key, out string cached))
        {
            return Result.Ok(cached);
        }

        using var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(20);
        using var request = new HttpRequestMessage(HttpMethod.Post, settings.TokenEndpoint)
        {
            Content = new StringContent(new JsonObject
            {
                ["client_id"] = settings.ClientId.Trim(),
                ["client_secret"] = settings.ClientSecret.Trim(),
                ["grant_type"] = "client_credentials",
                ["scope"] = GrabSettings.Scope
            }.ToJsonString(), Encoding.UTF8, "application/json")
        };
        request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };
        using var response = await client.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        JsonNode json = null;
        try
        {
            json = string.IsNullOrWhiteSpace(text) ? null : JsonNode.Parse(text);
        }
        catch (JsonException)
        {
            // Reported below.
        }

        var token = json?["access_token"]?.ToString();
        if (!response.IsSuccessStatusCode || string.IsNullOrWhiteSpace(token))
        {
            _logger.LogInformation("GrabExpress token refused: {Status}", (int)response.StatusCode);
            return Result.Fail<string>("GrabExpress từ chối Client ID / Client secret.");
        }

        var seconds = json?["expires_in"]?.GetValueKind() == JsonValueKind.Number ? json["expires_in"].GetValue<double>() : 3600;
        _cache.Set(key, token, TimeSpan.FromSeconds(Math.Max(60, seconds - 120)));
        return Result.Ok(token);
    }
}
