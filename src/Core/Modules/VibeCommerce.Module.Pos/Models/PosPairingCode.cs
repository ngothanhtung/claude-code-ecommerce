using System;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Pos.Models;

/// <summary>
/// One-time code an admin hands to a new device to pair it with a register (stored hashed, short-lived). Creating a code
/// ends the register's earlier unused ones.
/// </summary>
public class PosPairingCode : EntityBase
{
    public long RegisterId { get; set; }

    public PosRegister Register { get; set; }

    /// <summary>Lower-case hex SHA-256 of the normalized (upper-case) code.</summary>
    [Required]
    [StringLength(64)]
    public string CodeHash { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public long CreatedById { get; set; }

    public User CreatedBy { get; set; }

    public DateTimeOffset ExpiresOn { get; set; }

    /// <summary>When a device used it (or when a newer code replaced it).</summary>
    public DateTimeOffset? UsedOn { get; set; }

    /// <summary>The device it paired, when used.</summary>
    public long? DeviceId { get; set; }
}
