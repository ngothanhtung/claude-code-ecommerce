using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace VibeCommerce.Module.Core.FrontStoreWeb.ViewModels;

/// <summary>A portal of the storefront (vendor, shipper): its name, home and menu, for <c>_PortalLayout</c> (ViewData["Portal"]).</summary>
public sealed class PortalInfo
{
    public const string ViewDataKey = "Portal";

    /// <summary><c>AccountAudiences</c> value of the portal's accounts.</summary>
    public string Audience { get; init; }

    /// <summary>English UI-string key of the portal's name.</summary>
    public string NameKey { get; init; }

    /// <summary>Lucide icon of the portal.</summary>
    public string Icon { get; init; }

    /// <summary>Root of the portal ("/vendor"), relative to the language prefix.</summary>
    public string HomePath { get; init; }

    public IReadOnlyList<PortalNavItem> Nav { get; init; } = [];
}

/// <param name="LabelKey">English UI-string key.</param>
/// <param name="Path">Path relative to the language prefix.</param>
public sealed record PortalNavItem(string LabelKey, string Path, string Icon);

public class PortalLoginViewModel
{
    [Required(ErrorMessage = "The {0} field is required.")]
    [EmailAddress]
    public string Email { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    [DataType(DataType.Password)]
    public string Password { get; set; }

    public bool RememberMe { get; set; }
}

public class PortalForgotPasswordViewModel
{
    [Required(ErrorMessage = "The {0} field is required.")]
    [EmailAddress]
    public string Email { get; set; }
}

public class PortalResetPasswordViewModel
{
    [Required(ErrorMessage = "The {0} field is required.")]
    [EmailAddress]
    public string Email { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    public string Code { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 8)]
    [DataType(DataType.Password)]
    public string Password { get; set; }

    [DataType(DataType.Password)]
    [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
    public string ConfirmPassword { get; set; }

    /// <summary>The link was an invitation (the account has no password yet).</summary>
    public bool Invite { get; set; }
}

public class PortalChangePasswordViewModel
{
    [Required(ErrorMessage = "The {0} field is required.")]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 8)]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; }

    [DataType(DataType.Password)]
    [Compare("NewPassword", ErrorMessage = "The new password and confirmation password do not match.")]
    public string ConfirmPassword { get; set; }
}
