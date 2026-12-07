using System;
using System.Net;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Core.BackOffice.Services;

/// <summary>
/// Invitation and password reset emails of portal accounts (vendor users, shippers). The link goes to the portal on the
/// theme storefront: <c>{FrontStore:BaseUrl}/vendor/reset-password?email=&amp;code=</c> (or <c>/shipper/…</c>), base URL
/// from configuration, never from the request.
/// </summary>
public interface IPortalAccountEmailService
{
    Task<Result> SendInvite(User user);

    Task<Result> SendPasswordReset(User user);
}

public class PortalAccountEmailService(UserManager<User> userManager, IEmailSender emailSender, IConfiguration configuration,
    ILogger<PortalAccountEmailService> logger) : IPortalAccountEmailService
{
    public const string NoBaseUrl = "Chưa cấu hình địa chỉ cửa hàng (FrontStore:BaseUrl), không gửi được email.";

    private readonly UserManager<User> _userManager = userManager;
    private readonly IEmailSender _emailSender = emailSender;
    private readonly IConfiguration _configuration = configuration;
    private readonly ILogger<PortalAccountEmailService> _logger = logger;

    public Task<Result> SendInvite(User user) => Send(user, invite: true);

    public Task<Result> SendPasswordReset(User user) => Send(user, invite: false);

    private async Task<Result> Send(User user, bool invite)
    {
        var audience = AccountTypes.Audience(user.AccountType);
        if (Array.IndexOf(AccountAudiences.Portals, audience) < 0)
        {
            return Result.Fail("Tài khoản này không thuộc cổng người bán hay người giao hàng.");
        }

        var baseUrl = _configuration["FrontStore:BaseUrl"]?.TrimEnd('/');
        if (string.IsNullOrEmpty(baseUrl) || !Uri.TryCreate(baseUrl, UriKind.Absolute, out _))
        {
            return Result.Fail(NoBaseUrl);
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var link = $"{baseUrl}{AccountAudiences.PortalPath(audience)}/reset-password?email={Uri.EscapeDataString(user.Email)}&code={PasswordResetCode.Encode(token)}"
            + (invite ? "&invite=1" : "");

        var portal = user.AccountType == AccountType.Shipper ? "cổng người giao hàng" : "cổng người bán";
        var name = WebUtility.HtmlEncode(user.FullName ?? user.Email);
        var href = WebUtility.HtmlEncode(link);
        var (subject, body) = invite
            ? ($"Tài khoản {portal}",
                $"<p>Chào {name},</p><p>Cửa hàng đã tạo cho bạn tài khoản {portal} <b>{WebUtility.HtmlEncode(user.Email)}</b>.</p>"
                + $"<p>Đặt mật khẩu để bắt đầu: <a href=\"{href}\">{href}</a></p><p>Liên kết có hiệu lực trong một ngày.</p>")
            : ($"Đặt lại mật khẩu {portal}",
                $"<p>Chào {name},</p><p>Cửa hàng vừa gửi cho bạn liên kết đặt lại mật khẩu {portal}.</p>"
                + $"<p>Đặt mật khẩu mới: <a href=\"{href}\">{href}</a></p><p>Liên kết có hiệu lực trong một ngày. Nếu bạn không cần, hãy bỏ qua email này.</p>");
        try
        {
            await _emailSender.SendEmailAsync(user.Email, subject, body, true);
            return Result.Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not send the portal account email to user {UserId}", user.Id);
            return Result.Fail(StaffAccountEmailService.SendFailed);
        }
    }
}
