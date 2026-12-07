using System;
using System.Net;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Core.FrontStore.Services;

/// <summary>
/// Password of vendor and shipper accounts (the portals on the storefront hosts). Each call names the account type, so a
/// vendor's reset link never works for a customer account and the reverse; staff accounts reset in the back office only.
/// </summary>
public interface IPortalAccountService
{
    /// <summary>Emails a reset link to an active account of <paramref name="type"/>; does nothing (silently) otherwise.</summary>
    Task SendPasswordReset(AccountType type, string email, Func<string, string, string> resetLink);

    Task<IdentityResult> ResetPassword(AccountType type, string email, string code, string newPassword);

    /// <summary>Changes the password of the signed-in portal account (renews its security stamp: other sessions end).</summary>
    Task<IdentityResult> ChangePassword(long userId, AccountType type, string currentPassword, string newPassword);
}

public class PortalAccountService(
    UserManager<User> userManager,
    IEmailSender emailSender,
    IStringLocalizerFactory stringLocalizerFactory,
    ILogger<PortalAccountService> logger) : IPortalAccountService
{
    private readonly UserManager<User> _userManager = userManager;
    private readonly IEmailSender _emailSender = emailSender;
    private readonly IStringLocalizer _localizer = stringLocalizerFactory.Create(null);
    private readonly ILogger<PortalAccountService> _logger = logger;

    public static bool IsPortal(AccountType type) => type is AccountType.Vendor or AccountType.Shipper;

    public async Task SendPasswordReset(AccountType type, string email, Func<string, string, string> resetLink)
    {
        var user = await Find(type, email);
        if (user == null)
        {
            return;
        }

        var code = await _userManager.GeneratePasswordResetTokenAsync(user);
        var link = WebUtility.HtmlEncode(resetLink(user.Email, code));
        try
        {
            await _emailSender.SendEmailAsync(user.Email, _localizer["Reset password"],
                _localizer["Please reset your password by clicking this link: {0}", $"<a href=\"{link}\">{link}</a>"], true);
        }
        catch (Exception ex)
        {
            // Callers answer the same either way (a failure must not reveal that the account exists).
            _logger.LogError(ex, "Could not send the password reset email to portal user {UserId}", user.Id);
        }
    }

    public async Task<IdentityResult> ResetPassword(AccountType type, string email, string code, string newPassword)
    {
        var user = await Find(type, email);
        return user == null
            ? IdentityResult.Failed(_userManager.ErrorDescriber.InvalidToken())
            : await _userManager.ResetPasswordAsync(user, code, newPassword);
    }

    public async Task<IdentityResult> ChangePassword(long userId, AccountType type, string currentPassword, string newPassword)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null || user.AccountType != type || !IsPortal(type) || !user.IsActive || user.IsDeleted)
        {
            return IdentityResult.Failed(_userManager.ErrorDescriber.DefaultError());
        }

        return await _userManager.ChangePasswordAsync(user, currentPassword ?? "", newPassword ?? "");
    }

    private async Task<User> Find(AccountType type, string email)
    {
        if (!IsPortal(type) || string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        var user = await _userManager.FindByEmailAsync(email.Trim());
        return user is { IsActive: true, IsDeleted: false } && user.AccountType == type ? user : null;
    }
}
