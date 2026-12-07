using System;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Inventory.Models;

/// <summary>Who the store buys goods from (goods receipts, returns to supplier). Not the marketplace sellers (Vendor).</summary>
public class Supplier : EntityBase
{
    [StringLength(50)]
    public string Code { get; set; }

    [Required]
    [StringLength(450)]
    public string Name { get; set; }

    [StringLength(50)]
    public string TaxCode { get; set; }

    [StringLength(450)]
    public string ContactName { get; set; }

    [StringLength(50)]
    public string Phone { get; set; }

    [StringLength(450)]
    public string Email { get; set; }

    [StringLength(1000)]
    public string Address { get; set; }

    [StringLength(2000)]
    public string Note { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedOn { get; set; }
}
