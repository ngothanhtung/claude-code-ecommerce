using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Localization;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStore.Services;
using VibeCommerce.Module.Core.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Core.FrontStoreWeb.Controllers;

/// <summary>
/// Sign-in pages of a portal (vendor, shipper) on the theme storefront: <c>{portal}/login</c>, <c>logout</c>,
/// <c>forgot-password</c>, <c>reset-password</c> (the link the back office emails, <c>?email=&amp;code=</c>, Base64Url code)
/// and <c>password</c>. A portal derives from it with <c>[Route("vendor")]</c> and <c>[AccountAudience("vendor")]</c>; the
/// sign-in only accepts accounts of <see cref="AccountType"/> (<see cref="SignInAudience"/>), never customers.
/// </summary>
[ApiExplorerSettings(IgnoreApi = true)]
public abstract class PortalAccountControllerBase(
    SignInManager<User> signInManager,
    UserManager<User> userManager,
    SignInAudience signInAudience,
    IPortalAccountService portalAccounts,
    IStringLocalizerFactory localizerFactory) : Controller
{
    public const string LoginView = "~/Areas/Core/Views/Portal/Login.cshtml";

    private readonly SignInManager<User> _signInManager = signInManager;
    private readonly UserManager<User> _userManager = userManager;
    private readonly SignInAudience _signInAudience = signInAudience;
    private readonly IPortalAccountService _portalAccounts = portalAccounts;
    private readonly IStringLocalizer _localizer = localizerFactory.Create(null);

    /// <summary>The account type the portal signs in.</summary>
    protected abstract AccountType AccountType { get; }

    protected abstract PortalInfo Portal { get; }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        ViewData[PortalInfo.ViewDataKey] = Portal;
        base.OnActionExecuting(context);
    }

    [HttpGet("login")]
    [AllowAnonymous]
    public IActionResult Login(string returnUrl = null)
    {
        if (AccountAudiences.Of(User) == Portal.Audience)
        {
            return Redirect(Home());
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(LoginView, new PortalLoginViewModel());
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(PortalLoginViewModel model, string returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
        {
            return View(LoginView, model);
        }

        // Only accounts of this portal's type pass CanSignInAsync; customers, staff and the other portal get the wrong-password answer.
        _signInAudience.Expected = AccountType;
        var result = await _signInManager.PasswordSignInAsync(model.Email.Trim(), model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            return Redirect(IsPortalUrl(returnUrl) ? returnUrl : Home());
        }

        ModelState.AddModelError(string.Empty, result.IsLockedOut
            ? _localizer["Too many failed attempts. Try again in a few minutes."]
            : _localizer["Invalid login attempt."]);
        return View(LoginView, model);
    }

    [HttpPost("logout")]
    [ValidateAntiForgeryToken]
    [AllowAnyAccount]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return Redirect(Url.Content($"~{Portal.HomePath}/login"));
    }

    [HttpGet("forgot-password")]
    [AllowAnonymous]
    public IActionResult ForgotPassword() => View("~/Areas/Core/Views/Portal/ForgotPassword.cshtml", new PortalForgotPasswordViewModel());

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(PortalForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("~/Areas/Core/Views/Portal/ForgotPassword.cshtml", model);
        }

        // Same answer whether or not the email has an account of this portal.
        await _portalAccounts.SendPasswordReset(AccountType, model.Email,
            (email, token) => $"{Request.Scheme}://{Request.Host}{Url.Content($"~{Portal.HomePath}/reset-password")}?email={System.Uri.EscapeDataString(email)}&code={PasswordResetCode.Encode(token)}");
        ViewData["Sent"] = true;
        return View("~/Areas/Core/Views/Portal/ForgotPassword.cshtml", model);
    }

    [HttpGet("reset-password")]
    [AllowAnonymous]
    public IActionResult ResetPassword(string email = null, string code = null, bool invite = false) =>
        View("~/Areas/Core/Views/Portal/ResetPassword.cshtml", new PortalResetPasswordViewModel { Email = email, Code = code, Invite = invite });

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(PortalResetPasswordViewModel model)
    {
        const string view = "~/Areas/Core/Views/Portal/ResetPassword.cshtml";
        if (!ModelState.IsValid)
        {
            return View(view, model);
        }

        var token = PasswordResetCode.Decode(model.Code);
        var result = token == null
            ? IdentityResult.Failed(_userManager.ErrorDescriber.InvalidToken())
            : await _portalAccounts.ResetPassword(AccountType, model.Email, token, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Code == "InvalidToken"
                    ? _localizer["The reset link is invalid or has expired."]
                    : _localizer[error.Description]);
            }

            return View(view, model);
        }

        ViewData["Done"] = true;
        return View(view, model);
    }

    [HttpGet("password")]
    public IActionResult Password() => View("~/Areas/Core/Views/Portal/ChangePassword.cshtml", new PortalChangePasswordViewModel());

    [HttpPost("password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Password(PortalChangePasswordViewModel model)
    {
        const string view = "~/Areas/Core/Views/Portal/ChangePassword.cshtml";
        if (!ModelState.IsValid)
        {
            return View(view, model);
        }

        var userId = long.Parse(_userManager.GetUserId(User));
        var result = await _portalAccounts.ChangePassword(userId, AccountType, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Code == "PasswordMismatch" ? _localizer["Incorrect password."] : _localizer[error.Description]);
            }

            return View(view, model);
        }

        // The new security stamp ended the other sessions; this one stays.
        var user = await _userManager.FindByIdAsync(userId.ToString());
        _signInAudience.Expected = AccountType;
        await _signInManager.RefreshSignInAsync(user);
        ViewData["Done"] = true;
        return View(view, new PortalChangePasswordViewModel());
    }

    protected string Home() => Url.Content("~" + Portal.HomePath);

    /// <summary>A local URL inside this portal (no open redirect, no jump into the shop).</summary>
    private bool IsPortalUrl(string url)
    {
        if (string.IsNullOrEmpty(url) || !Url.IsLocalUrl(url))
        {
            return false;
        }

        var home = Home();
        var path = url.Split('?', '#')[0].TrimEnd('/');
        return path.Equals(home, System.StringComparison.OrdinalIgnoreCase) || path.StartsWith(home + "/", System.StringComparison.OrdinalIgnoreCase);
    }
}
