using System;
using System.Linq;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Core.FrontStore.Services;

namespace VibeCommerce.Module.Core.FrontStoreApi.Controllers
{
    /// <summary>
    /// Shopper sign-in for headless clients with bearer tokens (ASP.NET Core Identity): login and register return
    /// { tokenType, accessToken, expiresIn, refreshToken }; send "Authorization: Bearer {accessToken}".
    /// Signing in (or registering) with a guest token moves the guest's cart to the account.
    /// </summary>
    [Route(Prefix + "/auth")]
    [EnableRateLimiting(RateLimits.Auth)]
    public class AuthApiController : StoreApiControllerBase
    {
        private readonly SignInManager<User> _signInManager;
        private readonly UserManager<User> _userManager;
        private readonly IOptionsMonitor<BearerTokenOptions> _bearerTokenOptions;
        private readonly ICustomerAccountService _customerAccountService;
        private readonly IConfiguration _configuration;

        public AuthApiController(
            SignInManager<User> signInManager,
            UserManager<User> userManager,
            IOptionsMonitor<BearerTokenOptions> bearerTokenOptions,
            ICustomerAccountService customerAccountService,
            IConfiguration configuration)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _bearerTokenOptions = bearerTokenOptions;
            _customerAccountService = customerAccountService;
            _configuration = configuration;
        }

        public class RegisterRequest
        {
            [Required, EmailAddress, StringLength(256)]
            public string Email { get; set; }

            [Required, StringLength(100)]
            public string Password { get; set; }

            [Required, StringLength(450)]
            public string FullName { get; set; }

            [Phone, StringLength(450)]
            public string PhoneNumber { get; set; }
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

            /// <summary>The <c>code</c> query value of the emailed link.</summary>
            [Required]
            public string Code { get; set; }

            [Required, StringLength(100)]
            public string NewPassword { get; set; }
        }

        public class LoginRequest
        {
            [Required, EmailAddress]
            public string Email { get; set; }

            [Required]
            public string Password { get; set; }
        }

        public class RefreshRequest
        {
            [Required]
            public string RefreshToken { get; set; }
        }

        /// <summary>Email + password; the response body is the token (written by the bearer handler).</summary>
        [HttpPost("login")]
        [ProducesResponseType(typeof(AccessTokenResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Login(LoginRequest request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            // Guest accounts (anonymous carts) cannot sign in.
            if (user == null || await _userManager.IsInRoleAsync(user, "guest"))
            {
                return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid email or password.");
            }

            _signInManager.AuthenticationScheme = IdentityConstants.BearerScheme;
            var result = await _signInManager.PasswordSignInAsync(user, request.Password, isPersistent: false, lockoutOnFailure: true);
            if (!result.Succeeded)
            {
                return Problem(statusCode: StatusCodes.Status401Unauthorized, title: result.IsLockedOut ? "Account locked, try again later." : "Invalid email or password.");
            }

            return new EmptyResult();
        }

        /// <summary>
        /// Creates a customer account and signs it in (the response body is the token). 422 <c>email-taken</c>;
        /// 400 with <c>errors.password</c> when the password does not meet the policy.
        /// </summary>
        [HttpPost("register")]
        [ProducesResponseType(typeof(AccessTokenResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> Register(RegisterRequest request)
        {
            var (result, user) = await _customerAccountService.Register(request.Email, request.Password, request.FullName, request.PhoneNumber);
            if (!result.Succeeded)
            {
                if (result.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName"))
                {
                    return Failure("email-taken", "An account with this email already exists.");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(error.Code.StartsWith("Password") ? "password" : "email", error.Description);
                }

                return ValidationProblem(ModelState);
            }

            _signInManager.AuthenticationScheme = IdentityConstants.BearerScheme;
            await _signInManager.SignInAsync(user, isPersistent: false);
            return new EmptyResult();
        }

        /// <summary>
        /// Emails a password reset link (always 202, whether or not the email has an account). The link goes to
        /// <c>FrontStoreApi:PasswordResetUrl</c> (your page, gets <c>?email=&amp;code=</c>), else to the storefront's page.
        /// </summary>
        [HttpPost("forgot-password")]
        [ProducesResponseType(StatusCodes.Status202Accepted)]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request)
        {
            var page = _configuration["FrontStoreApi:PasswordResetUrl"];
            if (string.IsNullOrWhiteSpace(page))
            {
                var storefront = _configuration["FrontStore:BaseUrl"];
                page = (string.IsNullOrWhiteSpace(storefront) ? $"{Request.Scheme}://{Request.Host}" : storefront).TrimEnd('/') + "/Core/Account/ResetPassword";
            }

            await _customerAccountService.SendPasswordReset(request.Email,
                (email, code) => $"{page}{(page.Contains('?') ? "&" : "?")}email={Uri.EscapeDataString(email)}&code={Uri.EscapeDataString(code)}");
            return Accepted();
        }

        /// <summary>Sets a new password with the emailed code. 422 <c>invalid-reset-code</c>; 400 with <c>errors.newPassword</c> for the policy.</summary>
        [HttpPost("reset-password")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
        {
            var result = await _customerAccountService.ResetPassword(request.Email, request.Code, request.NewPassword);
            if (result.Succeeded)
            {
                return NoContent();
            }

            if (result.Errors.Any(e => e.Code == "InvalidToken"))
            {
                return Failure("invalid-reset-code", "The reset link is invalid or has expired.");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("newPassword", error.Description);
            }

            return ValidationProblem(ModelState);
        }

        /// <summary>A new token pair from a refresh token (fails once the user's security stamp changed).</summary>
        [HttpPost("refresh")]
        [ProducesResponseType(typeof(AccessTokenResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Refresh(RefreshRequest request)
        {
            var ticket = _bearerTokenOptions.Get(IdentityConstants.BearerScheme).RefreshTokenProtector.Unprotect(request.RefreshToken);
            if (ticket?.Properties?.ExpiresUtc is not { } expiresUtc || DateTimeOffset.UtcNow >= expiresUtc
                || await _signInManager.ValidateSecurityStampAsync(ticket.Principal) is not { } user)
            {
                return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid or expired refresh token.");
            }

            var principal = await _signInManager.CreateUserPrincipalAsync(user);
            return SignIn(principal, IdentityConstants.BearerScheme);
        }
    }
}
