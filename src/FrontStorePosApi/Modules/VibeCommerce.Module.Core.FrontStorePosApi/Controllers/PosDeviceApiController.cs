using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Pos.Services;

namespace VibeCommerce.Module.Core.FrontStorePosApi.Controllers;

/// <summary>Pairing a computer with a cash register using the one-time code shown in the back office.</summary>
[Route(Prefix + "/devices")]
public class PosDeviceApiController(IPosDeviceService devices, IAuditLogger audit) : PosApiControllerBase
{
    private readonly IPosDeviceService _devices = devices;
    private readonly IAuditLogger _audit = audit;

    public class PairRequest
    {
        /// <summary>The 8-character code (case, spaces and dashes ignored).</summary>
        [Required]
        public string Code { get; set; }

        /// <summary>Name shown in the back office ("PC-QUAY-1").</summary>
        [Required, StringLength(200)]
        public string DeviceName { get; set; }
    }

    public record PairedRegister(long Id, string Code, string Name);

    /// <summary><see cref="Secret"/> is returned this once: send <c>X-Pos-Device: {deviceId}.{secret}</c> on every request.</summary>
    public record PairResponse(long DeviceId, string Secret, PairedRegister Register);

    /// <summary>Uses a pairing code (once, within 10 minutes). 422 <c>pos-pairing-code-invalid</c>; 429 after 5 tries a minute.</summary>
    [HttpPost("pair")]
    [AllowAnonymous]
    [EnableRateLimiting(PosRateLimits.Pair)]
    [ProducesResponseType(typeof(PairResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Pair(PairRequest request)
    {
        var result = await _devices.Pair(request.Code, request.DeviceName, HttpContext.Connection.RemoteIpAddress?.ToString());
        if (!result.Success)
        {
            await _audit.Log("pos.device.pair-failed", PosErrors.Describe(result.Error));
            return Failure(result.Error, PosErrors.Describe(result.Error));
        }

        var paired = result.Value;
        await _audit.Log("pos.device.paired", $"{paired.RegisterCode} / {request.DeviceName.Trim()}", "PosDevice", paired.DeviceId.ToString());
        return Ok(new PairResponse(paired.DeviceId, paired.Secret, new PairedRegister(paired.RegisterId, paired.RegisterCode, paired.RegisterName)));
    }
}
