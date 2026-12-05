namespace VibeCommerce.Module.Pricing.Models;

/// <summary>What a discount applies to (values as in nopCommerce).</summary>
public enum DiscountType
{
    /// <summary>The order total: goods after product and subtotal discounts plus the shipping fee after its discount (payment fees are not known yet).</summary>
    AssignedToOrderTotal = 1,

    /// <summary>Lines of the chosen products (a parent product covers its variants).</summary>
    AssignedToProducts = 2,

    /// <summary>Lines of products in the chosen categories (optionally their subcategories).</summary>
    AssignedToCategories = 5,

    /// <summary>Lines of products of the chosen brands (nopCommerce "manufacturers").</summary>
    AssignedToBrands = 6,

    /// <summary>The shipping fee.</summary>
    AssignedToShipping = 10,

    /// <summary>The order subtotal: the goods after product discounts (shipping not included).</summary>
    AssignedToOrderSubTotal = 20
}

public enum DiscountLimitation
{
    Unlimited = 0,

    /// <summary>LimitationTimes orders in total.</summary>
    NTimesOnly = 15,

    /// <summary>LimitationTimes orders per customer.</summary>
    NTimesPerCustomer = 25
}
