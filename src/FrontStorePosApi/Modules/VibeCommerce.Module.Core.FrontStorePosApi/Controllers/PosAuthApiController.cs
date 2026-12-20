using System;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using VibeCommerce.Module.Core.FrontStorePosApi.Security;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Security;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Pos.Security;
using VibeCommerce.Module.Pos.Services;

namespace VibeCommerce.Module.Core.FrontStorePosApi.Controllers;

/// <summary>
/// Cashier sign-in on a paired device (bearer tokens: access 15 minutes, refresh 12 hours). Only active staff holding
/// <c>pos.sell</c>; any other account gets the wrong-password answer. Tokens carry the device id and work on that device only.
/// Two-step sign-in for accounts with 2FA: <c>login</c> answers <c>{ requiresTwoFactor, twoFactorToken }</c> (valid 5
/// minutes on this device), then <c>login-2fa</c> with the authenticator or recovery code.
/// </summary>
[Route(Prefix + "/auth")]
[EnableRateLimiting(PosRateLimits.Auth)]
public class PosAuthApiController(
    SignInManager<User> signInManager,
    UserManager<User> userManager,
    IPermissionService permissions,
    IPosContext posContext,
    IOptionsMonitor<BearerTokenOptions> bearerTokenOptions,
    IDataProtectionProvider dataProtection,
    IConfiguration configuration,
    IAuditLogger audit) : PosApiControllerBase
{
    public const string InvalidCredentials = "pos-invalid-credentials";
    public const string LockedOut = "pos-locked-out";
    public const string TwoFactorInvalid = "pos-two-factor-invalid";
    public const string TwoFactorExpired = "pos-two-factor-expired";
    public const string InvalidRefreshToken = "pos-invalid-refresh-token";

    public static readonly TimeSpan TwoFactorTokenLifetime = TimeSpan.FromMinutes(5);

    private readonly SignInManager<User> _signInManager = signInManager;
    private readonly UserManager<User> _userManager = userManager;
    private readonly IPermissionService _permissions = permissions;
    private readonly IPosContext _posContext = posContext;
    private readonly IOptionsMonitor<BearerTokenOptions> _bearerTokenOptions = bearerTokenOptions;
    private readonly ITimeLimitedDataProtector _twoFactorProtector =
        dataProtection.CreateProtector("VibeCommerce.Pos.TwoFactorLogin").ToTimeLimitedDataProtector();
    private readonly IConfiguration _configuration = configuration;
    private readonly IAuditLogger _audit = audit;

    public class LoginRequest
    {
        [Required, EmailAddress]
        public string Email { get; set; }

        [Required]
        public string Password { get; set; }
    }

    public class LoginTwoFactorRequest
    {
        [Required]
        public string TwoFactorToken { get; set; }

        [Required]
        public string Code { get; set; }

        public bool UseRecoveryCode { get; set; }
    }

    public class RefreshRequest
    {
        [Required]
        public string RefreshToken { get; set; }
    }

    /// <summary>Second step needed: send the code with <see cref="TwoFactorToken"/> to <c>auth/login-2fa</c>.</summary>
    public record TwoFactorChallenge(bool RequiresTwoFactor, string TwoFactorToken);

    public record CashierRegister(long Id, string Code, string Name, long WarehouseId, string Template);

    public record CashierDevice(long Id, string Name);

    /// <summary>How the store shows money (settings <c>Global.CurrencyCulture</c>, <c>Global.CurrencyDecimalPlace</c>).</summary>
    public record CashierStore(string CurrencyCulture, int CurrencyDecimalPlace);

    public record CashierInfo(long Id, string FullName, string Email, CashierRegister Register, CashierDevice Device, string[] Permissions, CashierStore Store);

    private long DeviceId => _posContext.Device.DeviceId;

    private string DeviceText => $"{_posContext.Device.RegisterCode} / {_posContext.Device.DeviceName}";

    /// <summary>
    /// Email + password. The body is the token pair, or a <see cref="TwoFactorChallenge"/>. 401 <c>pos-invalid-credentials</c>
    /// (also for accounts that are not active staff), 401 <c>pos-locked-out</c>, 403 <c>pos-permission-required</c>.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AccessTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(TwoFactorChallenge), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null)
        {
            await _audit.Log("auth.pos.login-failed", $"{DeviceText}: email không tồn tại", email: request.Email);
            return WrongCredentials();
        }

        var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (result.IsLockedOut)
        {
            await _audit.Log("auth.pos.locked-out", DeviceText, user: user);
            return Failure(LockedOut, "Tài khoản tạm bị khoá vì nhập sai nhiều lần, thử lại sau ít phút.", StatusCodes.Status401Unauthorized);
        }

        if (!result.Succeeded)
        {
            await _audit.Log("auth.pos.login-failed", $"{DeviceText}: {(result.IsNotAllowed ? "tài khoản không được đăng nhập máy bán hàng" : "sai mật khẩu")}", user: user);
            return WrongCredentials();
        }

        if (await _userManager.GetTwoFactorEnabledAsync(user))
        {
            var payload = string.Join('|', user.Id.ToString(CultureInfo.InvariantCulture), await _userManager.GetSecurityStampAsync(user),
                DeviceId.ToString(CultureInfo.InvariantCulture));
            return Accepted(new TwoFactorChallenge(true, _twoFactorProtector.Protect(payload, TwoFactorTokenLifetime)));
        }

        return await Complete(user, "password");
    }

    /// <summary>
    /// Second step with the authenticator code (or a recovery code). 401 <c>pos-two-factor-invalid</c>,
    /// <c>pos-two-factor-expired</c> (start again), <c>pos-locked-out</c>; 403 <c>pos-permission-required</c>.
    /// </summary>
    [HttpPost("login-2fa")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AccessTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> LoginTwoFactor(LoginTwoFactorRequest request)
    {
        var user = await TwoFactorUser(request.TwoFactorToken);
        if (user == null)
        {
            return Failure(TwoFactorExpired, "Phiên đăng nhập đã hết, đăng nhập lại.", StatusCodes.Status401Unauthorized);
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            await _audit.Log("auth.pos.locked-out", DeviceText, user: user);
            return Failure(LockedOut, "Tài khoản tạm bị khoá vì nhập sai nhiều lần, thử lại sau ít phút.", StatusCodes.Status401Unauthorized);
        }

        // Authenticator codes are often typed "123 456"; recovery codes keep their own dashes.
        var code = new string((request.Code ?? "").Where(c => !char.IsWhiteSpace(c) && (request.UseRecoveryCode || c != '-')).ToArray());
        var valid = request.UseRecoveryCode
            ? (await _userManager.RedeemTwoFactorRecoveryCodeAsync(user, code)).Succeeded
            : await _userManager.VerifyTwoFactorTokenAsync(user, _userManager.Options.Tokens.AuthenticatorTokenProvider, code);
        if (!valid)
        {
            await _userManager.AccessFailedAsync(user);
            await _audit.Log("auth.pos.two-factor-failed", $"{DeviceText}: {(request.UseRecoveryCode ? "mã khôi phục sai" : "mã xác thực sai")}", user: user);
            return Failure(TwoFactorInvalid, "Mã xác thực không đúng.", StatusCodes.Status401Unauthorized);
        }

        await _userManager.ResetAccessFailedCountAsync(user);
        return await Complete(user, request.UseRecoveryCode ? "recovery-code" : "two-factor");
    }

    /// <summary>
    /// New token pair from a refresh token issued on this device. Refused (401 <c>pos-invalid-refresh-token</c>) when it
    /// expired, the security stamp changed or the account was disabled; 403 <c>pos-permission-required</c> once
    /// <c>pos.sell</c> was taken away.
    /// </summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AccessTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Refresh(RefreshRequest request)
    {
        var ticket = _bearerTokenOptions.Get(IdentityConstants.BearerScheme).RefreshTokenProtector.Unprotect(request.RefreshToken);
        if (ticket?.Properties?.ExpiresUtc is not { } expiresUtc || DateTimeOffset.UtcNow >= expiresUtc
            || ticket.Principal.FindFirstValue(PosClaims.Device) != DeviceId.ToString(CultureInfo.InvariantCulture)
            || await _signInManager.ValidateSecurityStampAsync(ticket.Principal) is not { } user
            || user.AccountType != AccountType.Staff)
        {
            return Failure(InvalidRefreshToken, "Phiên đăng nhập đã hết hạn, đăng nhập lại.", StatusCodes.Status401Unauthorized);
        }

        var principal = await Principal(user);
        if (!await _permissions.HasAny(principal, [PosPermissions.Sell]))
        {
            await _audit.Log("auth.pos.permission-denied", DeviceText, user: user);
            return PermissionRequired();
        }

        return SignIn(principal, IdentityConstants.BearerScheme);
    }

    /// <summary>Records the sign-out; the app forgets its tokens (bearer tokens cannot be recalled before they expire).</summary>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        await _audit.Log("auth.pos.logout", DeviceText);
        return NoContent();
    }

    /// <summary>The signed-in cashier, the register and device they sell on, and their permissions.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(CashierInfo), StatusCodes.Status200OK)]
    public async Task<IActionResult> Me()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Unauthorized();
        }

        var device = _posContext.Device;
        var granted = await _permissions.GetGranted(User);
        return Ok(new CashierInfo(user.Id, user.FullName, user.Email,
            new CashierRegister(device.RegisterId, device.RegisterCode, device.RegisterName, device.WarehouseId, device.Template == VibeCommerce.Module.Pos.Models.PosRegisterTemplate.Restaurant ? "restaurant" : "retail"),
            new CashierDevice(device.DeviceId, device.DeviceName),
            [.. granted.Where(x => x.StartsWith("pos.", StringComparison.Ordinal)).Order()],
            new CashierStore(_configuration["Global.CurrencyCulture"] ?? "vi-VN",
                int.TryParse(_configuration["Global.CurrencyDecimalPlace"], out var places) ? places : 0)));
    }

    private async Task<IActionResult> Complete(User user, string method)
    {
        if (!await _permissions.HasAny(await Principal(user), [PosPermissions.Sell]))
        {
            await _audit.Log("auth.pos.permission-denied", DeviceText, user: user);
            return PermissionRequired();
        }

        _signInManager.AuthenticationScheme = IdentityConstants.BearerScheme;
        await _signInManager.SignInWithClaimsAsync(user, isPersistent: false, [DeviceClaim()]);
        await _audit.Log("auth.pos.login", $"{DeviceText} ({method})", user: user);
        return new EmptyResult();
    }

    /// <summary>The account of a valid 2FA token issued on this device, still with the same security stamp.</summary>
    private async Task<User> TwoFactorUser(string token)
    {
        string payload;
        try
        {
            payload = _twoFactorProtector.Unprotect(token ?? "");
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return null;
        }

        var parts = payload.Split('|');
        if (parts.Length != 3 || parts[2] != DeviceId.ToString(CultureInfo.InvariantCulture))
        {
            return null;
        }

        var user = await _userManager.FindByIdAsync(parts[0]);
        return user != null && await _userManager.GetSecurityStampAsync(user) == parts[1] && await _signInManager.CanSignInAsync(user) ? user : null;
    }

    private async Task<ClaimsPrincipal> Principal(User user)
    {
        var principal = await _signInManager.CreateUserPrincipalAsync(user);
        ((ClaimsIdentity)principal.Identity!).AddClaim(DeviceClaim());
        return principal;
    }

    private Claim DeviceClaim() => new(PosClaims.Device, DeviceId.ToString(CultureInfo.InvariantCulture));

    private ObjectResult WrongCredentials() => Failure(InvalidCredentials, "Email hoặc mật khẩu không đúng.", StatusCodes.Status401Unauthorized);

    private ObjectResult PermissionRequired() =>
        Failure(PosErrors.PermissionRequired, PosErrors.Describe(PosErrors.PermissionRequired), StatusCodes.Status403Forbidden);
}
