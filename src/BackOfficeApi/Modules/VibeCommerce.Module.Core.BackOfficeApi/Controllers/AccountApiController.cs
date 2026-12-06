using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using QRCoder;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.BackOfficeApi.Filters;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Core.BackOfficeApi.Controllers;

/// <summary>
/// Sign-in and account security for the back office. The frontend proxy keeps API requests same-origin. The app uses the
/// .Vibe.BackOffice cookie and echoes the XSRF-TOKEN cookie in the X-XSRF-Token header.
/// Only staff accounts (<see cref="AccountType.Staff"/>, active) can sign in: <see cref="VibeSignInManager{TUser}"/> refuses the others
/// with the same answer as a wrong password, so the form does not reveal which emails belong to customers.
/// Accounts with two-step sign-in answer the password step with <c>requiresTwoFactor</c>, then <c>login-2fa</c> takes the code.
/// Every sign-in, failure, password and two-step change goes to the audit log.
/// </summary>
[ApiController]
[Route("api/account")]
[SkipAuditLog]
[AllowWithoutTwoFactor]
public class AccountApiController(SignInManager<User> signInManager, UserManager<User> userManager, IAntiforgery antiforgery,
    IWorkContext workContext, IConfiguration configuration, IBackOfficeContext backOffice, IAuditLogger auditLogger,
    IStaffAccountEmailService accountEmails) : ControllerBase
{
    public const string XsrfCookieName = "XSRF-TOKEN";

    private const string WrongCredentials = "Email hoặc mật khẩu không đúng.";
    private const string LockedOut = "Tài khoản tạm bị khoá do đăng nhập sai nhiều lần. Thử lại sau.";
    private const string ExpiredPage = "Phiên làm việc đã hết hạn, tải lại trang rồi thử lại.";

    private readonly SignInManager<User> _signInManager = signInManager;
    private readonly UserManager<User> _userManager = userManager;
    private readonly IAntiforgery _antiforgery = antiforgery;
    private readonly IWorkContext _workContext = workContext;
    private readonly IConfiguration _configuration = configuration;
    private readonly IBackOfficeContext _backOffice = backOffice;
    private readonly IAuditLogger _audit = auditLogger;
    private readonly IStaffAccountEmailService _accountEmails = accountEmails;

    /// <summary>Issues the XSRF-TOKEN cookie for the current (possibly anonymous) user.</summary>
    [HttpGet("antiforgery")]
    [AllowAnonymous]
    public IActionResult Antiforgery()
    {
        IssueXsrfCookie();
        return NoContent();
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(BackOfficeRateLimits.Auth)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        // Sign-in is a cookie-setting POST from the browser, so it needs the XSRF token too
        // (the global filter only checks requests that are already authenticated).
        if (!await AntiforgeryValid())
        {
            return BadRequest(new { error = ExpiredPage });
        }

        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null)
        {
            await _audit.Log("auth.login-failed", "Email không tồn tại", email: request.Email);
            return Unauthorized(new { error = WrongCredentials });
        }

        var result = await _signInManager.PasswordSignInAsync(user, request.Password, request.RememberMe, lockoutOnFailure: true);
        if (result.RequiresTwoFactor)
        {
            // Identity keeps the account in a short-lived two-factor cookie until the code arrives.
            return Ok(new { requiresTwoFactor = true });
        }

        return await SignInAnswer(user, result, "Mật khẩu");
    }

    /// <summary>Second step: the authenticator app code (or a recovery code) of the account that passed the password step.</summary>
    [HttpPost("login-2fa")]
    [AllowAnonymous]
    [EnableRateLimiting(BackOfficeRateLimits.Auth)]
    public async Task<IActionResult> LoginTwoFactor([FromBody] TwoFactorLoginRequest request)
    {
        if (!await AntiforgeryValid())
        {
            return BadRequest(new { error = ExpiredPage });
        }

        var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();
        if (user == null)
        {
            return Unauthorized(new { error = "Phiên đăng nhập đã hết hạn, hãy nhập lại email và mật khẩu.", code = "two-factor-expired" });
        }

        var code = new string((request.Code ?? "").Where(c => !char.IsWhiteSpace(c)).ToArray());
        var result = request.UseRecoveryCode
            ? await _signInManager.TwoFactorRecoveryCodeSignInAsync(code)
            : await _signInManager.TwoFactorAuthenticatorSignInAsync(code.Replace("-", ""), request.RememberMe, request.RememberMachine);
        if (!result.Succeeded && !result.IsLockedOut)
        {
            await _audit.Log("auth.two-factor-failed", request.UseRecoveryCode ? "Mã khôi phục sai" : "Mã xác thực sai", user: user);
            return Unauthorized(new { error = request.UseRecoveryCode ? "Mã khôi phục không đúng hoặc đã dùng." : "Mã xác thực không đúng." });
        }

        return await SignInAnswer(user, result, request.UseRecoveryCode ? "Mật khẩu + mã khôi phục" : "Mật khẩu + xác thực hai bước");
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await _audit.Log("auth.logout");
        await _signInManager.SignOutAsync();
        HttpContext.User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity());
        IssueXsrfCookie();
        return NoContent();
    }

    /// <summary>Emails a link to the back office's reset page. Always 202, so the form does not reveal which emails are staff.</summary>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting(BackOfficeRateLimits.Auth)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
    {
        if (!await AntiforgeryValid())
        {
            return BadRequest(new { error = ExpiredPage });
        }

        if (await FindStaff(request.Email) is { } user)
        {
            var sent = user.PasswordHash == null ? await _accountEmails.SendInvite(user) : await _accountEmails.SendPasswordReset(user);
            await _audit.Log("auth.password-reset-requested", sent.Success ? null : sent.Error, user: user);
        }

        return Accepted();
    }

    /// <summary>Sets a new password with the code of a reset or invitation link (also unlocks the account).</summary>
    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting(BackOfficeRateLimits.Auth)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
    {
        if (!await AntiforgeryValid())
        {
            return BadRequest(new { error = ExpiredPage });
        }

        const string invalidLink = "Liên kết đặt mật khẩu đã hết hạn hoặc không hợp lệ. Hãy yêu cầu liên kết mới.";
        var user = await FindStaff(request.Email);
        var token = _accountEmails.DecodeCode(request.Code);
        if (user == null || token == null)
        {
            return BadRequest(new { error = invalidLink });
        }

        var result = await _userManager.ResetPasswordAsync(user, token, request.Password);
        if (!result.Succeeded)
        {
            return BadRequest(new { error = result.Errors.Any(x => x.Code == "InvalidToken") ? invalidLink : result.Describe() });
        }

        user.EmailConfirmed = true;
        await _userManager.UpdateAsync(user);
        await _userManager.SetLockoutEndDateAsync(user, null);
        await _userManager.ResetAccessFailedCountAsync(user);
        await _audit.Log("auth.password-reset", user: user);
        return NoContent();
    }

    /// <summary>The signed-in back office user and the display settings the app needs.</summary>
    [HttpGet("/api/admin-shell/me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var user = await _workContext.GetCurrentUser();
        return Ok(new
        {
            user.Id,
            user.FullName,
            user.Email,
            IsAdmin = _backOffice.IsAdministrator,
            // Expanded permissions (".manage" includes ".view"); the app hides menus and actions the user lacks.
            Permissions = (await _backOffice.GetPermissions()).Order(),
            user.TwoFactorEnabled,
            TwoFactorRequired = SecuritySettings.Read(_configuration).RequireStaffTwoFactor,
            CurrencyCulture = _configuration["Global.CurrencyCulture"] ?? "en-US",
            CurrencyDecimalPlace = int.TryParse(_configuration["Global.CurrencyDecimalPlace"], out var places) ? places : 2,
            StorefrontUrl = _configuration["FrontStore:BaseUrl"] ?? "/"
        });
    }

    /// <summary>Account security page: two-step sign-in state.</summary>
    [HttpGet("security")]
    [Authorize]
    public async Task<IActionResult> Security()
    {
        var user = await _userManager.GetUserAsync(User);
        return Ok(new
        {
            user.Email,
            user.TwoFactorEnabled,
            RecoveryCodesLeft = user.TwoFactorEnabled ? await _userManager.CountRecoveryCodesAsync(user) : 0,
            TwoFactorRequired = SecuritySettings.Read(_configuration).RequireStaffTwoFactor,
            user.LastSignedInOn
        });
    }

    [HttpPost("password")]
    [Authorize]
    [EnableRateLimiting(BackOfficeRateLimits.Auth)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        var user = await _userManager.GetUserAsync(User);
        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword ?? "", request.NewPassword ?? "");
        if (!result.Succeeded)
        {
            return BadRequest(new { error = result.Errors.Any(x => x.Code == "PasswordMismatch") ? "Mật khẩu hiện tại không đúng." : result.Describe() });
        }

        // The new security stamp signs out the other sessions; this one gets a fresh cookie.
        await _signInManager.RefreshSignInAsync(user);
        await _audit.Log("auth.password-changed", user: user);
        return NoContent();
    }

    /// <summary>Starts two-step sign-in: the authenticator key, its otpauth URI and a QR code (PNG data URL) to scan.</summary>
    [HttpPost("two-factor/setup")]
    [Authorize]
    public async Task<IActionResult> SetupTwoFactor()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user.TwoFactorEnabled)
        {
            return BadRequest(new { error = "Xác thực hai bước đang bật." });
        }

        var key = await _userManager.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrEmpty(key))
        {
            await _userManager.ResetAuthenticatorKeyAsync(user);
            // Resetting the key renews the security stamp: keep this session.
            await _signInManager.RefreshSignInAsync(user);
            key = await _userManager.GetAuthenticatorKeyAsync(user);
        }

        var issuer = _configuration["BackOffice:TwoFactorIssuer"] is { Length: > 0 } configured ? configured : "VibeCommerce";
        var uri = $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(user.Email)}?secret={key}&issuer={Uri.EscapeDataString(issuer)}&digits=6";
        return Ok(new { SharedKey = FormatKey(key), AuthenticatorUri = uri, QrCode = QrPng(uri) });
    }

    /// <summary>Checks a code from the app, turns two-step sign-in on and returns the recovery codes (shown once).</summary>
    [HttpPost("two-factor/enable")]
    [Authorize]
    [EnableRateLimiting(BackOfficeRateLimits.Auth)]
    public async Task<IActionResult> EnableTwoFactor([FromBody] TwoFactorCodeRequest request)
    {
        var user = await _userManager.GetUserAsync(User);
        var code = new string((request.Code ?? "").Where(char.IsDigit).ToArray());
        if (!await _userManager.VerifyTwoFactorTokenAsync(user, _userManager.Options.Tokens.AuthenticatorTokenProvider, code))
        {
            return BadRequest(new { error = "Mã xác thực không đúng. Kiểm tra giờ trên điện thoại rồi thử lại." });
        }

        await _userManager.SetTwoFactorEnabledAsync(user, true);
        var recoveryCodes = await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);
        await _signInManager.RefreshSignInAsync(user);
        await _audit.Log("auth.two-factor-enabled", user: user);
        return Ok(new { recoveryCodes });
    }

    /// <summary>Turns two-step sign-in off (password required; refused while the store requires it).</summary>
    [HttpPost("two-factor/disable")]
    [Authorize]
    [EnableRateLimiting(BackOfficeRateLimits.Auth)]
    public async Task<IActionResult> DisableTwoFactor([FromBody] PasswordConfirmRequest request)
    {
        if (SecuritySettings.Read(_configuration).RequireStaffTwoFactor)
        {
            return BadRequest(new { error = "Cửa hàng bắt buộc xác thực hai bước, không tắt được." });
        }

        var user = await _userManager.GetUserAsync(User);
        if (!await _userManager.CheckPasswordAsync(user, request.Password ?? ""))
        {
            return BadRequest(new { error = "Mật khẩu không đúng." });
        }

        await _userManager.SetTwoFactorEnabledAsync(user, false);
        await _userManager.ResetAuthenticatorKeyAsync(user);
        await _signInManager.ForgetTwoFactorClientAsync();
        await _signInManager.RefreshSignInAsync(user);
        await _audit.Log("auth.two-factor-disabled", user: user);
        return NoContent();
    }

    /// <summary>New recovery codes (the old ones stop working).</summary>
    [HttpPost("two-factor/recovery-codes")]
    [Authorize]
    [EnableRateLimiting(BackOfficeRateLimits.Auth)]
    public async Task<IActionResult> NewRecoveryCodes([FromBody] PasswordConfirmRequest request)
    {
        var user = await _userManager.GetUserAsync(User);
        if (!user.TwoFactorEnabled)
        {
            return BadRequest(new { error = "Xác thực hai bước đang tắt." });
        }

        if (!await _userManager.CheckPasswordAsync(user, request.Password ?? ""))
        {
            return BadRequest(new { error = "Mật khẩu không đúng." });
        }

        var recoveryCodes = await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);
        await _audit.Log("auth.recovery-codes-renewed", user: user);
        return Ok(new { recoveryCodes });
    }

    private async Task<IActionResult> SignInAnswer(User user, Microsoft.AspNetCore.Identity.SignInResult result, string method)
    {
        if (result.IsLockedOut)
        {
            await _audit.Log("auth.locked-out", user: user);
            return StatusCode(StatusCodes.Status423Locked, new { error = LockedOut });
        }

        if (!result.Succeeded)
        {
            await _audit.Log("auth.login-failed", result.IsNotAllowed ? "Tài khoản không được đăng nhập trang quản trị" : "Sai mật khẩu", user: user);
            return Unauthorized(new { error = WrongCredentials });
        }

        await _audit.Log("auth.login", method, user: user);
        // Antiforgery tokens are bound to the user, so issue a new one for the signed-in user.
        HttpContext.User = await _signInManager.CreateUserPrincipalAsync(user);
        IssueXsrfCookie();
        return Ok(new { user.Id, user.FullName, user.Email });
    }

    private async Task<bool> AntiforgeryValid()
    {
        try
        {
            await _antiforgery.ValidateRequestAsync(HttpContext);
            return true;
        }
        catch (AntiforgeryValidationException)
        {
            return false;
        }
    }

    private async Task<User> FindStaff(string email)
    {
        var user = string.IsNullOrWhiteSpace(email) ? null : await _userManager.FindByEmailAsync(email.Trim());
        return user is { AccountType: AccountType.Staff, IsActive: true, IsDeleted: false } ? user : null;
    }

    private void IssueXsrfCookie()
    {
        var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
        Response.Cookies.Append(XsrfCookieName, tokens.RequestToken,
            new CookieOptions { HttpOnly = false, IsEssential = true, Secure = true, SameSite = SameSiteMode.Strict });
    }

    private static string FormatKey(string key)
    {
        var result = new StringBuilder();
        for (var i = 0; i < key.Length; i += 4)
        {
            result.Append(key.AsSpan(i, Math.Min(4, key.Length - i))).Append(' ');
        }

        return result.ToString().TrimEnd().ToLowerInvariant();
    }

    private static string QrPng(string text)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
        return "data:image/png;base64," + Convert.ToBase64String(new PngByteQRCode(data).GetGraphic(6));
    }

    public class LoginRequest
    {
        [Required, EmailAddress]
        public string Email { get; set; }

        [Required]
        public string Password { get; set; }

        public bool RememberMe { get; set; }
    }

    public class TwoFactorLoginRequest
    {
        [Required]
        public string Code { get; set; }

        /// <summary>Same as the password step: a persistent cookie.</summary>
        public bool RememberMe { get; set; }

        /// <summary>Skip the code on this browser for a while (Identity's two-factor remember cookie).</summary>
        public bool RememberMachine { get; set; }

        public bool UseRecoveryCode { get; set; }
    }

    public class ForgotPasswordRequest
    {
        [Required, EmailAddress]
        public string Email { get; set; }
    }

    public class ResetPasswordRequest
    {
        [Required, EmailAddress]
        public string Email { get; set; }

        [Required]
        public string Code { get; set; }

        [Required]
        public string Password { get; set; }
    }

    public class ChangePasswordRequest
    {
        [Required]
        public string CurrentPassword { get; set; }

        [Required]
        public string NewPassword { get; set; }
    }

    public class TwoFactorCodeRequest
    {
        [Required]
        public string Code { get; set; }
    }

    public class PasswordConfirmRequest
    {
        [Required]
        public string Password { get; set; }
    }
}
