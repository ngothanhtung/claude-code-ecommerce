using System;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Inventory.Models;

namespace VibeCommerce.Module.Pos.Models;

/// <summary>A cash register (point of sale) of the store: sells from one warehouse, paired with one or more devices.</summary>
public class PosRegister : EntityBase
{
    [Required]
    [StringLength(450)]
    public string Name { get; set; }

    /// <summary>Short code shown on receipts and lists ("Q1"); stored upper-case, unique.</summary>
    [Required]
    [StringLength(20)]
    public string Code { get; set; }

    /// <summary>Where its sales are held and taken from (an active warehouse of the store, not of a vendor).</summary>
    public long WarehouseId { get; set; }

    public Warehouse Warehouse { get; set; }

    /// <summary>What the app shows: a shop counter, or a restaurant / café with tables, open orders and kitchen tickets.</summary>
    public PosRegisterTemplate Template { get; set; } = PosRegisterTemplate.Retail;

    /// <summary>A register no longer in use pairs no device, opens no shift and sells nothing.</summary>
    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedOn { get; set; }

    public DateTimeOffset LatestUpdatedOn { get; set; }
}
