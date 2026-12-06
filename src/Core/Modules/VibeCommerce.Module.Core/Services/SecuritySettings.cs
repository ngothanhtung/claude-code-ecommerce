using System.Collections.Generic;
using System.Globalization;
using Microsoft.Extensions.Configuration;

namespace VibeCommerce.Module.Core.Services;

/// <summary>Back-office security settings (app settings "Security.*", edited on the staff page).</summary>
public sealed class SecuritySettings
{
    public const string Prefix = "Security.";

    public const int DefaultAuditLogRetentionDays = 180;

    /// <summary>Every staff member must turn on two-step sign-in before using the back office.</summary>
    public bool RequireStaffTwoFactor { get; set; }

    /// <summary>Audit log rows older than this are deleted (30–3650 days).</summary>
    public int AuditLogRetentionDays { get; set; } = DefaultAuditLogRetentionDays;

    public static SecuritySettings Read(IConfiguration configuration) => new()
    {
        RequireStaffTwoFactor = configuration.GetValue(Prefix + nameof(RequireStaffTwoFactor), false),
        AuditLogRetentionDays = configuration.GetValue(Prefix + nameof(AuditLogRetentionDays), DefaultAuditLogRetentionDays)
    };

    public IReadOnlyDictionary<string, string> ToAppSettings() => new Dictionary<string, string>
    {
        [Prefix + nameof(RequireStaffTwoFactor)] = RequireStaffTwoFactor ? "true" : "false",
        [Prefix + nameof(AuditLogRetentionDays)] = AuditLogRetentionDays.ToString(CultureInfo.InvariantCulture)
    };
}
