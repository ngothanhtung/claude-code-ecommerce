using System.Collections.Generic;
using VibeCommerce.Module.Pricing.Models;

namespace VibeCommerce.Module.Pricing.Services;

/// <summary>
/// The discounts of a cart: automatic ones plus the entered coupon's. <see cref="Succeeded"/> is false only when
/// a coupon was entered and cannot be used (<see cref="ErrorMessage"/>); the automatic discounts are computed anyway.
/// </summary>
public class CouponValidationResult
{
    public bool Succeeded { get; set; }

    public string ErrorMessage { get; set; }

    /// <summary>The entered coupon is valid but a better discount of the same kind already applies (not an error when ordering).</summary>
    public bool CouponOutranked { get; set; }

    /// <summary>Discount on the goods: <see cref="ProductDiscountAmount"/> + <see cref="OrderDiscountAmount"/> (shipping not included).</summary>
    public decimal DiscountAmount => ProductDiscountAmount + OrderDiscountAmount;

    public decimal ProductDiscountAmount { get; set; }

    /// <summary>Order-level discount: <see cref="SubTotalDiscountAmount"/> + <see cref="OrderTotalDiscountAmount"/>.</summary>
    public decimal OrderDiscountAmount => SubTotalDiscountAmount + OrderTotalDiscountAmount;

    /// <summary>"Assigned to order subtotal" discounts.</summary>
    public decimal SubTotalDiscountAmount { get; set; }

    /// <summary>"Assigned to order total" discounts (their base includes the shipping fee once known).</summary>
    public decimal OrderTotalDiscountAmount { get; set; }

    /// <summary>Discount on the shipping fee (0 while the fee is unknown).</summary>
    public decimal ShippingDiscountAmount { get; set; }

    /// <summary>The entered coupon, when it is used.</summary>
    public string CouponCode { get; set; }

    public long? CouponId { get; set; }

    /// <summary>Type of the entered coupon's discount, when it is used (shipping: applied once the fee is known).</summary>
    public DiscountType? CouponDiscountType { get; set; }

    /// <summary>Names of the applied discounts, comma-separated.</summary>
    public string CouponRuleName { get; set; }

    public IList<AppliedDiscount> AppliedDiscounts { get; set; } = [];

    /// <summary>Product-level discount of each discounted line.</summary>
    public IList<DiscountedProduct> DiscountedProducts { get; set; } = [];
}

public record AppliedDiscount(long CartRuleId, string Name, DiscountType Type, long? CouponId, decimal Amount);
