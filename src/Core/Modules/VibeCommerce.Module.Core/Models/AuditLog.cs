using System;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Core.Models;

/// <summary>
/// One back-office action: sign-ins (also failed ones), password and two-step sign-in changes, and every change made through
/// the admin API. <see cref="UserId"/> has no foreign key (the row outlives the account; the email is kept as written).
/// Rows older than setting <c>Security.AuditLogRetentionDays</c> are deleted.
/// </summary>
public class AuditLog : EntityBase
{
    public long? UserId { get; set; }

    [StringLength(450)]
    public string UserEmail { get; set; }

    /// <summary>Stable key: "auth.login", "auth.login-failed", … or "{controller}.{action}" for admin API changes.</summary>
    [Required]
    [StringLength(100)]
    public string Action { get; set; }

    /// <summary>Area of the change (e.g. "staff", "orders"); null for sign-in events.</summary>
    [StringLength(100)]
    public string EntityType { get; set; }

    [StringLength(100)]
    public string EntityId { get; set; }

    [StringLength(1000)]
    public string Description { get; set; }

    /// <summary>HTTP method and path of admin API changes ("PUT /api/staff/12").</summary>
    [StringLength(450)]
    public string Request { get; set; }

    /// <summary>HTTP status of the answer (2xx = done; 4xx = refused, e.g. a validation error or missing permission).</summary>
    public int? StatusCode { get; set; }

    [StringLength(64)]
    public string IpAddress { get; set; }

    public DateTimeOffset CreatedOn { get; set; } = DateTimeOffset.UtcNow;
}
