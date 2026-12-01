using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using SimplCommerce.Module.Core.Extensions;
using SimplCommerce.Module.Core.Models;

namespace SimplCommerce.Module.Core.BackOffice.Controllers
{
    /// <summary>
    /// Sign-in for the back office. The app (backoffice-web) is served by the same host, so it uses the
    /// .Simpl.BackOffice cookie and echoes the XSRF-TOKEN cookie in the X-XSRF-Token header.
    /// Only users in the admin or vendor role can sign in.
    /// </summary>
    [ApiController]
    [Route("api/account")]
    public class AccountApiController : ControllerBase
    {
        public const string XsrfCookieName = "XSRF-TOKEN";

        private readonly SignInManager<User> _signInManager;
        private readonly UserManager<User> _userManager;
        private readonly IAntiforgery _antiforgery;
        private readonly IWorkContext _workContext;
        private readonly IConfiguration _configuration;

        public AccountApiController(SignInManager<User> signInManager, UserManager<User> userManager, IAntiforgery antiforgery,
            IWorkContext workContext, IConfiguration configuration)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _antiforgery = antiforgery;
            _workContext = workContext;
            _configuration = configuration;
        }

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
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            // Sign-in is a cookie-setting POST from the browser, so it needs the XSRF token too
            // (the global filter only checks requests that are already authenticated).
            try
            {
                await _antiforgery.ValidateRequestAsync(HttpContext);
            }
            catch (AntiforgeryValidationException)
            {
                return BadRequest(new { error = "Phiên làm việc đã hết hạn, tải lại trang rồi thử lại." });
            }

            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
            {
                return Unauthorized(new { error = "Email hoặc mật khẩu không đúng." });
            }

            var roles = await _userManager.GetRolesAsync(user);
            if (!roles.Contains("admin") && !roles.Contains("vendor"))
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { error = "Tài khoản này không có quyền vào trang quản trị." });
            }

            var result = await _signInManager.PasswordSignInAsync(user, request.Password, request.RememberMe, lockoutOnFailure: true);
            if (result.IsLockedOut)
            {
                return StatusCode(StatusCodes.Status423Locked, new { error = "Tài khoản tạm bị khoá do đăng nhập sai nhiều lần. Thử lại sau." });
            }

            if (!result.Succeeded)
            {
                return Unauthorized(new { error = "Email hoặc mật khẩu không đúng." });
            }

            // Antiforgery tokens are bound to the user, so issue a new one for the signed-in user.
            HttpContext.User = await _signInManager.CreateUserPrincipalAsync(user);
            IssueXsrfCookie();
            return Ok(new { user.Id, user.FullName, user.Email });
        }

        [HttpPost("logout")]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            HttpContext.User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity());
            IssueXsrfCookie();
            return NoContent();
        }

        /// <summary>The signed-in back office user and the display settings the app needs.</summary>
        [HttpGet("/api/admin-shell/me")]
        [Authorize(Roles = "admin, vendor")]
        public async Task<IActionResult> Me()
        {
            var user = await _workContext.GetCurrentUser();
            return Ok(new
            {
                user.Id,
                user.FullName,
                user.Email,
                IsAdmin = User.IsInRole("admin"),
                IsVendor = User.IsInRole("vendor"),
                CurrencyCulture = _configuration["Global.CurrencyCulture"] ?? "en-US",
                CurrencyDecimalPlace = int.TryParse(_configuration["Global.CurrencyDecimalPlace"], out var places) ? places : 2,
                StorefrontUrl = _configuration["FrontStore:BaseUrl"] ?? "/"
            });
        }

        private void IssueXsrfCookie()
        {
            var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
            Response.Cookies.Append(XsrfCookieName, tokens.RequestToken,
                new CookieOptions { HttpOnly = false, IsEssential = true, Secure = true, SameSite = SameSiteMode.Strict });
        }

        public class LoginRequest
        {
            [Required, EmailAddress]
            public string Email { get; set; }

            [Required]
            public string Password { get; set; }

            public bool RememberMe { get; set; }
        }
    }
}
