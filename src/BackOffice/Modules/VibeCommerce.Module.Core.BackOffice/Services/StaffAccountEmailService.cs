using System;
using System.Net;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Core.BackOffice.Services;

/// <summary>
/// Emails of staff accounts: the invitation of a new staff member and password resets, both linking to the back-office app's
/// <c>/reset-password</c> page (base URL from setting <c>BackOffice:BaseUrl</c>; never from the request, so a forged Host
/// header cannot redirect the link).
/// </summary>
public interface IStaffAccountEmailService
{
    /// <summary>The reset link and the code inside it (Base64Url of the Identity token), or a failure when no base URL is configured.</summary>
    Task<Result<string>> CreateResetLink(User user, bool invite);

    Task<Result> SendInvite(User user);

    Task<Result> SendPasswordReset(User user);

    /// <summary>Decodes the code of a reset link; null when it is malformed.</summary>
    string DecodeCode(string code);
}

public class StaffAccountEmailService(UserManager<User> userManager, IEmailSender emailSender, IConfiguration configuration,
    ILogger<StaffAccountEmailService> logger) : IStaffAccountEmailService
{
    public const string NoBaseUrl = "Chưa cấu hình địa chỉ trang quản trị (BackOffice:BaseUrl), không gửi được email.";
    public const string SendFailed = "Không gửi được email, kiểm tra cấu hình email của cửa hàng.";

    private readonly UserManager<User> _userManager = userManager;
    private readonly IEmailSender _emailSender = emailSender;
    private readonly IConfiguration _configuration = configuration;
    private readonly ILogger<StaffAccountEmailService> _logger = logger;

    public async Task<Result<string>> CreateResetLink(User user, bool invite)
    {
        var baseUrl = _configuration["BackOffice:BaseUrl"]?.TrimEnd('/');
        if (string.IsNullOrEmpty(baseUrl) || !Uri.TryCreate(baseUrl, UriKind.Absolute, out _))
        {
            return Result.Fail<string>(NoBaseUrl);
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var code = WebEncoders.Base64UrlEncode(System.Text.Encoding.UTF8.GetBytes(token));
        var link = $"{baseUrl}/reset-password?email={Uri.EscapeDataString(user.Email)}&code={code}" + (invite ? "&invite=1" : "");
        return Result.Ok(link);
    }

    public Task<Result> SendInvite(User user) => Send(user, invite: true);

    public Task<Result> SendPasswordReset(User user) => Send(user, invite: false);

    public string DecodeCode(string code)
    {
        try
        {
            return System.Text.Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code ?? ""));
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private async Task<Result> Send(User user, bool invite)
    {
        var link = await CreateResetLink(user, invite);
        if (!link.Success)
        {
            return Result.Fail(link.Error);
        }

        var name = WebUtility.HtmlEncode(user.FullName ?? user.Email);
        var href = WebUtility.HtmlEncode(link.Value);
        var (subject, body) = invite
            ? ("Lời mời quản trị cửa hàng",
                $"<p>Chào {name},</p><p>Bạn được mời làm nhân sự quản trị cửa hàng với tài khoản <b>{WebUtility.HtmlEncode(user.Email)}</b>.</p>"
                + $"<p>Đặt mật khẩu để bắt đầu: <a href=\"{href}\">{href}</a></p><p>Liên kết có hiệu lực trong một ngày.</p>")
            : ("Đặt lại mật khẩu trang quản trị",
                $"<p>Chào {name},</p><p>Bạn (hoặc quản trị viên) vừa yêu cầu đặt lại mật khẩu trang quản trị.</p>"
                + $"<p>Đặt mật khẩu mới: <a href=\"{href}\">{href}</a></p><p>Liên kết có hiệu lực trong một ngày. Nếu bạn không yêu cầu, hãy bỏ qua email này.</p>");
        try
        {
            await _emailSender.SendEmailAsync(user.Email, subject, body, true);
            return Result.Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not send the staff account email to user {UserId}", user.Id);
            return Result.Fail(SendFailed);
        }
    }
}
