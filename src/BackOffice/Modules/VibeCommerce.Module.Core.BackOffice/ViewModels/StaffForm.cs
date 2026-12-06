using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace VibeCommerce.Module.Core.BackOffice.ViewModels;

/// <summary>A back-office staff account.</summary>
public class StaffForm
{
    public long Id { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    [StringLength(450)]
    public string FullName { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    [EmailAddress]
    public string Email { get; set; }

    public string PhoneNumber { get; set; }

    /// <summary>Required for a new account unless <see cref="SendInvite"/>; on update, empty = keep the current password.</summary>
    public string Password { get; set; }

    /// <summary>New account without a password: emails a link to set one (the account waits for it).</summary>
    public bool SendInvite { get; set; }

    /// <summary>Staff roles (<c>Role.Scope = Staff</c>); at least one.</summary>
    public IList<long> RoleIds { get; set; } = [];

    /// <summary>False = cannot sign in (sessions end within a minute).</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Read only: the signed-in user's own account (cannot be disabled or deleted by themselves).</summary>
    public bool IsCurrentUser { get; set; }

    /// <summary>Read only: the signed-in user may change this account (it holds no permission they lack).</summary>
    public bool CanEdit { get; set; } = true;

    /// <summary>Read only.</summary>
    public DateTimeOffset? LastSignedInOn { get; set; }

    /// <summary>Read only: two-step sign-in is on (an admin can only turn it off).</summary>
    public bool TwoFactorEnabled { get; set; }

    /// <summary>Read only: invited, no password set yet.</summary>
    public bool IsPendingInvite { get; set; }
}

/// <summary>Search object of POST api/staff/grid.</summary>
public class StaffGridFilter
{
    /// <summary>Full name or email.</summary>
    public string Search { get; set; }

    /// <summary>Staff holding any of these roles.</summary>
    public List<long> RoleIds { get; set; } = [];

    /// <summary>"active" and/or "inactive"; empty = both.</summary>
    public List<string> Status { get; set; } = [];

    /// <summary>Store-local day range of the account's creation (see GridFilter).</summary>
    public string Created { get; set; }
}

/// <summary>Search object of POST api/audit-logs/grid.</summary>
public class AuditLogGridFilter
{
    /// <summary>Email, request path or description.</summary>
    public string Search { get; set; }

    public long? UserId { get; set; }

    /// <summary>"auth" (sign-ins, passwords, two-step sign-in) and/or "changes" (admin API changes); empty = both.</summary>
    public List<string> Kind { get; set; } = [];

    /// <summary>"ok" and/or "failed"; empty = both.</summary>
    public List<string> Result { get; set; } = [];

    /// <summary>Store-local day range (see GridFilter).</summary>
    public string Created { get; set; }
}

/// <summary>A row of the audit log.</summary>
public record AuditLogItem(long Id, DateTimeOffset CreatedOn, long? UserId, string UserEmail, string Action, string EntityType, string EntityId,
    string Description, string Request, int? StatusCode, string IpAddress);
