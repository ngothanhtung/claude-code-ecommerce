using System;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Pos.Models;

/// <summary>
/// A computer paired with a register. It proves itself on every request with its secret; only the secret's SHA-256 hash
/// is stored. Revoking it locks it out on its next request.
/// </summary>
public class PosDevice : EntityBase
{
    public long RegisterId { get; set; }

    public PosRegister Register { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; }

    /// <summary>Lower-case hex SHA-256 of the device secret.</summary>
    [Required]
    [StringLength(64)]
    public string SecretHash { get; set; }

    public DateTimeOffset PairedOn { get; set; }

    /// <summary>Staff member who created the pairing code it used.</summary>
    public long PairedById { get; set; }

    public User PairedBy { get; set; }

    public DateTimeOffset? LastSeenOn { get; set; }

    [StringLength(64)]
    public string LastSeenIp { get; set; }

    public DateTimeOffset? RevokedOn { get; set; }

    public long? RevokedById { get; set; }

    public User RevokedBy { get; set; }

    public bool IsRevoked => RevokedOn.HasValue;
}
