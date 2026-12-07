using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStore.Services;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Core.FrontStoreApi.Controllers;

/// <summary>
/// Bearer sign-in of a portal (vendor, shipper) for apps: <c>login</c>, <c>refresh</c>, <c>forgot-password</c> and
/// <c>password</c> under the portal's own route (<c>store/v1/vendor/auth</c>, <c>store/v1/shipper/auth</c>). Tokens of one
/// portal never refresh on another portal's or the customers' endpoint, and the customer sign-in never takes portal accounts.
/// A portal derives from it with its route and <c>[AccountAudience]</c>.
/// </summary>
[EnableRateLimiting(RateLimits.Auth)]
public abstract class PortalAuthApiControllerBase(
    SignInManager<User> signInManager,
    UserManager<User> userManager,
    SignInAudience signInAudience,
    IOptionsMonitor<BearerTokenOptions> bearerTokenOptions,
    IPortalAccountService portalAccounts,
    IConfiguration configuration) : StoreApiControllerBase
{
    private readonly SignInManager<User> _signInManager = signInManager;
    private readonly UserManager<User> _userManager = userManager;
    private readonly SignInAudience _signInAudience = signInAudience;
    private readonly IOptionsMonitor<BearerTokenOptions> _bearerTokenOptions = bearerTokenOptions;
    private readonly IPortalAccountService _portalAccounts = portalAccounts;
    private readonly IConfiguration _configuration = configuration;

    /// <summary>The account type the portal signs in.</summary>
    protected abstract AccountType AccountType { get; }

    /// <summary>The portal's path on the theme storefront ("/vendor"), whose reset page the emailed link opens.</summary>
    protected abstract string StorefrontPath { get; }

    public class PortalLoginRequest
    {
        [Required, EmailAddress]
        public string Email { get; set; }

        [Required]
        public string Password { get; set; }
    }

    public class PortalRefreshRequest
    {
        [Required]
        public string RefreshToken { get; set; }
    }

    public class PortalForgotPasswordRequest
    {
        [Required, EmailAddress]
        public string Email { get; set; }
    }

    public class PortalChangePasswordRequest
    {
        [Required]
        public string CurrentPassword { get; set; }

        [Required, StringLength(100)]
        public string NewPassword { get; set; }
    }

    /// <summary>Email + password of an account of this portal; the response body is the token pair.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AccessTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(PortalLoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user == null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid email or password.");
        }

        // Accounts of another type fail inside CanSignInAsync, like a wrong password (no hint that the email exists).
        _signInAudience.Expected = AccountType;
        _signInManager.AuthenticationScheme = IdentityConstants.BearerScheme;
        var result = await _signInManager.PasswordSignInAsync(user, request.Password, isPersistent: false, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: result.IsLockedOut ? "Account locked, try again later." : "Invalid email or password.");
        }

        return new EmptyResult();
    }

    /// <summary>A new token pair from a refresh token of this portal (fails once the account changed or was disabled).</summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AccessTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(PortalRefreshRequest request)
    {
        var ticket = _bearerTokenOptions.Get(IdentityConstants.BearerScheme).RefreshTokenProtector.Unprotect(request.RefreshToken);
        if (ticket?.Properties?.ExpiresUtc is not { } expiresUtc || DateTimeOffset.UtcNow >= expiresUtc
            || await _signInManager.ValidateSecurityStampAsync(ticket.Principal) is not { } user || user.AccountType != AccountType)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid or expired refresh token.");
        }

        var principal = await _signInManager.CreateUserPrincipalAsync(user);
        return SignIn(principal, IdentityConstants.BearerScheme);
    }

    /// <summary>Emails a link to the storefront's reset page of this portal (always 202).</summary>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> ForgotPassword(PortalForgotPasswordRequest request)
    {
        var storefront = _configuration["FrontStore:BaseUrl"];
        var page = (string.IsNullOrWhiteSpace(storefront) ? $"{Request.Scheme}://{Request.Host}" : storefront).TrimEnd('/') + StorefrontPath + "/reset-password";
        await _portalAccounts.SendPasswordReset(AccountType, request.Email,
            (email, token) => $"{page}?email={Uri.EscapeDataString(email)}&code={PasswordResetCode.Encode(token)}");
        return Accepted();
    }

    /// <summary>Changes the password; returns a fresh token pair (the security stamp changes, older tokens stop refreshing).
    /// 422 <c>password-incorrect</c>; 400 with <c>errors.newPassword</c> for the policy.</summary>
    [HttpPost("password")]
    [ProducesResponseType(typeof(AccessTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ChangePassword(PortalChangePasswordRequest request)
    {
        var userId = long.Parse(_userManager.GetUserId(User));
        var result = await _portalAccounts.ChangePassword(userId, AccountType, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            if (result.Errors.Any(e => e.Code == "PasswordMismatch"))
            {
                return Failure("password-incorrect", "The current password is incorrect.");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("newPassword", error.Description);
            }

            return ValidationProblem(ModelState);
        }

        var user = await _userManager.FindByIdAsync(userId.ToString());
        return SignIn(await _signInManager.CreateUserPrincipalAsync(user), IdentityConstants.BearerScheme);
    }
}
