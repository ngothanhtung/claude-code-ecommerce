using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Module.Core.FrontStorePosApi.Controllers;
using VibeCommerce.Module.Pos.Services;

namespace VibeCommerce.Module.Core.FrontStorePosApi.Security;

/// <summary>
/// Every <c>/pos/v1</c> request except pairing and health must come from a paired device: header
/// <c>X-Pos-Device: {deviceId}.{secret}</c> of a device that is not revoked, on a register in use (checked on every request,
/// no cache, so a revocation applies at once). The device is put in <see cref="IPosContext"/>. Otherwise 401
/// <c>device-not-paired</c>. Runs before authentication.
/// </summary>
public sealed class PosDeviceMiddleware(RequestDelegate next)
{
    private static readonly PathString Api = "/" + PosApiControllerBase.Prefix;
    private static readonly PathString[] Open = [Api + "/health", Api + "/devices/pair"];

    private readonly RequestDelegate _next = next;

    public async Task InvokeAsync(HttpContext context, IPosDeviceService devices, IPosContext posContext)
    {
        if (!context.Request.Path.StartsWithSegments(Api) || Array.Exists(Open, x => context.Request.Path.StartsWithSegments(x)))
        {
            await _next(context);
            return;
        }

        var device = await devices.Authenticate(context.Request.Headers[PosDeviceService.HeaderName], context.Connection.RemoteIpAddress?.ToString());
        if (device == null)
        {
            await Reject(context, PosErrors.DeviceNotPaired, PosErrors.Describe(PosErrors.DeviceNotPaired));
            return;
        }

        posContext.SetDevice(device);
        await _next(context);
    }

    /// <summary>401 ProblemDetails with a <c>code</c> the app switches on.</summary>
    internal static async Task Reject(HttpContext context, string code, string title)
    {
        var problem = new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = title, Extensions = { ["code"] = code } };
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await context.Response.WriteAsJsonAsync(problem, (System.Text.Json.JsonSerializerOptions)null, "application/problem+json");
    }
}

/// <summary>
/// After authentication: a cashier token works only on the device it was issued on (claim <see cref="PosClaims.Device"/>),
/// so a leaked token is useless on another computer. 401 <c>pos-token-device-mismatch</c> otherwise.
/// </summary>
public sealed class PosSessionDeviceMiddleware(RequestDelegate next)
{
    public const string TokenDeviceMismatch = "pos-token-device-mismatch";

    private readonly RequestDelegate _next = next;

    public async Task InvokeAsync(HttpContext context, IPosContext posContext)
    {
        if (context.User.Identity?.IsAuthenticated == true && posContext.Device is { } device
            && context.User.FindFirstValue(PosClaims.Device) != device.DeviceId.ToString(System.Globalization.CultureInfo.InvariantCulture))
        {
            await PosDeviceMiddleware.Reject(context, TokenDeviceMismatch, "Phiên đăng nhập này thuộc máy khác, đăng nhập lại.");
            return;
        }

        await _next(context);
    }
}

public static class PosDeviceApplicationBuilderExtensions
{
    /// <summary>Device check; call before <c>UseAuthentication</c>.</summary>
    public static IApplicationBuilder UsePosDevice(this IApplicationBuilder app) => app.UseMiddleware<PosDeviceMiddleware>();

    /// <summary>Token-device check; call right after <c>UseAuthentication</c>.</summary>
    public static IApplicationBuilder UsePosSessionDevice(this IApplicationBuilder app) => app.UseMiddleware<PosSessionDeviceMiddleware>();
}
