namespace VibeCommerce.Module.Pricing.BackOffice.ViewModels;

/// <summary>A product the discount applies to (display fields are read only).</summary>
public class CartRuleProductVm
{
    public long Id { get; set; }

    public string Name { get; set; }

    public bool IsPublished { get; set; }

    public string Sku { get; set; }

    public decimal Price { get; set; }

    public string ThumbnailImageUrl { get; set; }
}

/// <summary>
/// Selling price now of a discounted product (lowest and highest over its variants, or its own price), the number of
/// variants and whether a special price is lowering it.
/// </summary>
public record CartRuleProductPrice(long Id, decimal MinPrice, decimal MaxPrice, int VariantCount, bool OnSale);
