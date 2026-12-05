using VibeCommerce.Module.Catalog.Models;

namespace VibeCommerce.Module.Pricing.Models;

public class CartRuleBrand
{
    public long CartRuleId { get; set; }

    public CartRule CartRule { get; set; }

    public long BrandId { get; set; }

    public Brand Brand { get; set; }
}
