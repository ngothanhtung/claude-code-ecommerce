using System.Text.Json.Serialization;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Catalog.Models;

namespace VibeCommerce.Module.Orders.Models;

public class OrderItem : EntityBase
{
    [JsonIgnore]
    public Order Order { get; set; }

    public long ProductId { get; set; }

    [JsonIgnore]
    public Product Product { get; set; }

    public decimal ProductPrice { get; set; }

    public int Quantity { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal TaxPercent { get; set; }

    /// <summary>Recipient of the gift cards of a gift card product line (JSON of GiftCardInfo).</summary>
    public string GiftCardInfo { get; set; }
}
