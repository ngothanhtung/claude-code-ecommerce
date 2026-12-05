using System;
using System.Collections.Generic;
using System.Linq;
using VibeCommerce.Module.Pricing.Models;

namespace VibeCommerce.Module.Pricing.Services;

/// <summary>
/// The product-level discount rules shared by the cart (<see cref="CouponService"/>) and the back office (what a
/// product gets): which products a discount matches and how much it takes off.
/// </summary>
public static class CartRuleMatching
{
    /// <summary>
    /// Whether a products/categories/brands discount applies to a product, given the ids it can match: the product
    /// and its parent (variants), the categories and brands of both. <paramref name="categoryTree"/> (category id →
    /// parent id) is needed for "apply to subcategories" only.
    /// </summary>
    public static bool Matches(CartRule rule, IReadOnlySet<long> productIds, IReadOnlySet<long> categoryIds, IReadOnlySet<long> brandIds, IReadOnlyDictionary<long, long?> categoryTree) => rule.DiscountType switch
    {
        DiscountType.AssignedToProducts => rule.Products.Any(x => productIds.Contains(x.ProductId)),
        DiscountType.AssignedToBrands => rule.Brands.Any(x => brandIds.Contains(x.BrandId)),
        DiscountType.AssignedToCategories => rule.Categories.Any(x => categoryIds.Contains(x.CategoryId))
            || (rule.AppliedToSubCategories && categoryTree != null && categoryIds.Any(id => HasAncestor(id, rule.Categories.Select(c => c.CategoryId).ToHashSet(), categoryTree))),
        _ => false
    };

    /// <summary>
    /// The category of a category discount through which a product with <paramref name="categoryIds"/> is
    /// discounted (one of those categories, or an ancestor of one when the discount includes subcategories), else null.
    /// </summary>
    public static long? MatchedRuleCategory(CartRule rule, IEnumerable<long> categoryIds, IReadOnlyDictionary<long, long?> categoryTree)
    {
        var targets = rule.Categories.Select(c => c.CategoryId).ToHashSet();
        var ids = categoryIds.ToList();
        foreach (var id in ids.Where(targets.Contains))
        {
            return id;
        }

        if (!rule.AppliedToSubCategories || categoryTree == null)
        {
            return null;
        }

        foreach (var id in ids)
        {
            var seen = new HashSet<long>();
            var current = categoryTree.GetValueOrDefault(id);
            while (current is { } parent && seen.Add(parent))
            {
                if (targets.Contains(parent))
                {
                    return parent;
                }

                current = categoryTree.GetValueOrDefault(parent);
            }
        }

        return null;
    }

    /// <summary>Discount of one cart line: per unit on at most MaxDiscountedQuantity units, a percentage capped per line.</summary>
    public static decimal ProductDiscount(CartRule rule, decimal unitPrice, int quantity)
    {
        var units = Math.Min(quantity, rule.MaxDiscountedQuantity ?? quantity);
        if (units <= 0 || unitPrice <= 0)
        {
            return 0;
        }

        if (!rule.UsePercentage)
        {
            return Math.Min(rule.DiscountAmount, unitPrice) * units;
        }

        var amount = unitPrice * units * rule.DiscountPercentage / 100;
        return rule.MaxDiscountAmount is { } max ? Math.Min(amount, max) : amount;
    }

    /// <summary>The best for the shopper inside one group: the largest single discount, or all cumulative ones together.</summary>
    public static List<T> Best<T>(IReadOnlyList<T> candidates, Func<T, CartRule> rule, Func<T, decimal> amount)
    {
        if (candidates.Count == 0)
        {
            return [];
        }

        var single = candidates.OrderByDescending(amount).First();
        var cumulative = candidates.Where(x => rule(x).IsCumulative).ToList();
        return cumulative.Sum(amount) > amount(single) ? cumulative : [single];
    }

    private static bool HasAncestor(long categoryId, HashSet<long> ancestors, IReadOnlyDictionary<long, long?> tree)
    {
        var seen = new HashSet<long>();
        var current = tree.GetValueOrDefault(categoryId);
        while (current is { } id && seen.Add(id))
        {
            if (ancestors.Contains(id))
            {
                return true;
            }

            current = tree.GetValueOrDefault(id);
        }

        return false;
    }
}
