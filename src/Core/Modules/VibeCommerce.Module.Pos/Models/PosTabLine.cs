using System;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Pos.Models;

/// <summary>
/// An item of a tab, as sent to the kitchen. Items are only added by sending them; a mistake is voided (with a reason,
/// printed on a void ticket), never edited. Still to pay = <see cref="Quantity"/> − <see cref="VoidedQuantity"/> −
/// <see cref="PaidQuantity"/>. <see cref="PaidQuantity"/> includes bills waiting for a VietQR transfer (given back when
/// the transfer is cancelled).
/// </summary>
public class PosTabLine : EntityBase
{
    public long TabId { get; set; }

    public PosTab Tab { get; set; }

    public long ProductId { get; set; }

    public Product Product { get; set; }

    /// <summary>Name when sent (kitchen tickets and the tab show it even if the product is renamed later).</summary>
    [Required]
    [StringLength(450)]
    public string Name { get; set; }

    public int Quantity { get; set; }

    /// <summary>
    /// Price of one unit (with its add-ons) when sent: only for the running total the register shows; the bill is priced
    /// again when paid.
    /// </summary>
    public decimal UnitPrice { get; set; }

    public int VoidedQuantity { get; set; }

    public int PaidQuantity { get; set; }

    /// <summary>For the kitchen ("ít cay", "không hành").</summary>
    [StringLength(300)]
    public string Note { get; set; }

    /// <summary>
    /// Chosen options, JSON array of <c>PosTabLineOption</c> (group, option, name, add-on product). Options with a product
    /// are sold as their own order lines (one per unit of the item); the others only go to the kitchen.
    /// </summary>
    public string Options { get; set; }

    /// <summary>Kitchen station the item was sent to (null = no station set up).</summary>
    public long? StationId { get; set; }

    public PosKitchenStation Station { get; set; }

    /// <summary>The app's id of the round it was sent in (sending the same round twice adds nothing).</summary>
    public Guid BatchId { get; set; }

    public DateTimeOffset SentOn { get; set; }

    public long SentById { get; set; }

    public User SentBy { get; set; }

    [StringLength(300)]
    public string VoidReason { get; set; }
}
