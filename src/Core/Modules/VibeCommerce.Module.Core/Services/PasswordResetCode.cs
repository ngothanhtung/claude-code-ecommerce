using System;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace VibeCommerce.Module.Core.Services;

/// <summary>The Identity reset token as it travels in a link (<c>?code=</c>): Base64Url, so no character needs escaping.</summary>
public static class PasswordResetCode
{
    public static string Encode(string token) => WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token ?? ""));

    /// <summary>Null when the code is malformed.</summary>
    public static string Decode(string code)
    {
        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code ?? ""));
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
