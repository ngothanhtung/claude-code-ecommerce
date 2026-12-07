using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using VibeCommerce.Infrastructure;

namespace VibeCommerce.Module.Shipments.Services;

/// <summary>Reads a carrier's webhook call (both storefront hosts expose one) and picks the HTTP answer.</summary>
public static class CarrierWebhookReader
{
    /// <summary>Bodies above this size are not carrier status updates.</summary>
    public const int MaxBodyLength = 256 * 1024;

    public static async Task<CarrierWebhook> Read(HttpRequest request)
    {
        using var reader = new StreamReader(request.Body, Encoding.UTF8);
        var buffer = new char[MaxBodyLength + 1];
        var length = await reader.ReadBlockAsync(buffer, 0, buffer.Length);
        return new CarrierWebhook
        {
            Body = length > MaxBodyLength ? null : new string(buffer, 0, length),
            Headers = request.Headers.ToDictionary(x => x.Key, x => x.Value.ToString(), StringComparer.OrdinalIgnoreCase),
            Query = request.Query.ToDictionary(x => x.Key, x => x.Value.ToString(), StringComparer.OrdinalIgnoreCase)
        };
    }

    /// <summary>
    /// 200 when handled or ignored (unknown parcel), 403 for a wrong secret, 404 for an unknown carrier, 400 for an unreadable body.
    /// Carriers retry on 5xx only, so a failure on our side (exception) still gets a retry.
    /// </summary>
    public static int StatusCode(Result result) =>
        result.Success ? StatusCodes.Status200OK
        : result.Error == ResultErrors.Forbidden ? StatusCodes.Status403Forbidden
        : result.Error == ResultErrors.NotFound ? StatusCodes.Status404NotFound
        : StatusCodes.Status400BadRequest;
}
