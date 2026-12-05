using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Pricing.Models;

namespace VibeCommerce.Module.Pricing.Services;

/// <summary>
/// Computes the discounts of a cart like nopCommerce: every active automatic discount plus the one of the
/// entered coupon, filtered by date, limitation and requirements. Discounts of different groups add up
/// (product-level = products/categories/brands, order subtotal, shipping, order total); inside a group the shopper gets the best
/// of "the single largest discount" and "the sum of the cumulative ones".
/// </summary>
public class CouponService(
    IRepository<Coupon> couponRepository,
    IRepository<CartRule> cartRuleRepository,
    IRepository<CartRuleUsage> cartRuleUsageRepository,
    IRepository<Product> productRepository,
    IRepository<ProductLink> productLinkRepository,
    IRepository<Category> categoryRepository,
    IRepository<User> userRepository,
    IStringLocalizerFactory localizerFactory,
    ICurrencyService currencyService) : ICouponService
{
    private readonly IRepository<Coupon> _couponRepository = couponRepository;
    private readonly IRepository<CartRule> _cartRuleRepository = cartRuleRepository;
    private readonly IRepository<CartRuleUsage> _cartRuleUsageRepository = cartRuleUsageRepository;
    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IRepository<ProductLink> _productLinkRepository = productLinkRepository;
    private readonly IRepository<Category> _categoryRepository = categoryRepository;
    private readonly IRepository<User> _userRepository = userRepository;
    private readonly IStringLocalizer _localizer = localizerFactory.Create(null);
    private readonly ICurrencyService _currencyService = currencyService;

    /// <summary>A cart line with what discounts can match: its product and parent (variants), categories and brands of both.</summary>
    private sealed record Line(long ProductId, string Name, int Quantity, decimal UnitPrice, HashSet<long> ProductIds, HashSet<long> CategoryIds, HashSet<long> BrandIds)
    {
        public decimal Total => UnitPrice * Quantity;
    }

    private sealed record Candidate(CartRule Rule, decimal Amount);

    public async Task<CouponValidationResult> Validate(long customerId, string couponCode, CartInfoForCoupon cart)
    {
        var now = DateTimeOffset.UtcNow;
        var result = new CouponValidationResult { Succeeded = true };
        var lines = await LoadLines(cart);
        var subTotal = lines.Sum(x => x.Total);

        // The entered coupon (codes are matched regardless of case: PostgreSQL compares text case-sensitively).
        Coupon coupon = null;
        var code = (couponCode ?? string.Empty).Trim();
        if (code.Length > 0)
        {
            var lower = code.ToLower();
            coupon = await _couponRepository.Query().Include(x => x.CartRule).FirstOrDefaultAsync(x => x.Code.ToLower() == lower);
            var error = coupon == null || !coupon.CartRule.IsActive ? _localizer["The coupon {0} does not exist.", code]
                : coupon.CartRule.StartOn > now ? _localizer["The coupon {0} can be used from {1}.", code, coupon.CartRule.StartOn.Value.ToStoreTime().ToString("g")]
                : coupon.CartRule.EndOn <= now ? _localizer["The coupon {0} has expired.", code]
                : null;
            if (error != null)
            {
                result.Succeeded = false;
                result.ErrorMessage = error;
                coupon = null;
            }
        }

        var rules = await _cartRuleRepository.Query()
            .Include(x => x.Products).Include(x => x.Categories).Include(x => x.Brands).Include(x => x.CustomerGroups)
            .Where(x => x.IsActive && (x.StartOn == null || x.StartOn <= now) && (x.EndOn == null || x.EndOn > now))
            .Where(x => !x.IsCouponRequired || (coupon != null && x.Id == coupon.CartRuleId))
            .AsSplitQuery()
            .ToListAsync();

        var usable = new List<CartRule>();
        foreach (var rule in rules)
        {
            var problem = await CheckRequirements(rule, customerId, subTotal);
            if (problem == null)
            {
                usable.Add(rule);
            }
            else if (coupon != null && rule.Id == coupon.CartRuleId)
            {
                result.Succeeded = false;
                result.ErrorMessage = problem;
            }
        }

        var subCategories = usable.Any(x => x.DiscountType == DiscountType.AssignedToCategories && x.AppliedToSubCategories) ? await LoadCategoryTree() : null;
        var applied = new Dictionary<long, decimal>();
        void Apply(IEnumerable<Candidate> chosen)
        {
            foreach (var c in chosen)
            {
                applied[c.Rule.Id] = applied.GetValueOrDefault(c.Rule.Id) + c.Amount;
            }
        }

        // 1. Product-level discounts, line by line (caps apply to each product separately, as in nopCommerce).
        var productRules = usable.Where(x => x.IsProductLevel).ToList();
        foreach (var line in lines)
        {
            var candidates = productRules
                .Where(rule => Matches(rule, line, subCategories))
                .Select(rule => new Candidate(rule, ProductDiscount(rule, line)))
                .Where(x => x.Amount > 0)
                .ToList();
            var chosen = Best(candidates);
            var amount = Math.Min(chosen.Sum(x => x.Amount), line.Total);
            if (amount <= 0)
            {
                continue;
            }

            Apply(Scale(chosen, amount));
            result.DiscountedProducts.Add(new DiscountedProduct { Id = line.ProductId, Name = line.Name, Price = line.UnitPrice, Quantity = line.Quantity, DiscountAmount = amount });
        }

        result.ProductDiscountAmount = result.DiscountedProducts.Sum(x => x.DiscountAmount);

        // 2. Order subtotal: the goods after product discounts.
        var subTotalBase = Math.Max(subTotal - result.ProductDiscountAmount, 0);
        var subTotalChosen = Best([.. usable.Where(x => x.DiscountType == DiscountType.AssignedToOrderSubTotal).Select(rule => new Candidate(rule, Amount(rule, subTotalBase))).Where(x => x.Amount > 0)]);
        result.SubTotalDiscountAmount = Math.Min(subTotalChosen.Sum(x => x.Amount), subTotalBase);
        Apply(Scale(subTotalChosen, result.SubTotalDiscountAmount));

        // 3. Shipping, once the fee is known.
        if (cart.ShippingAmount is { } shipping && shipping > 0)
        {
            var shippingChosen = Best([.. usable.Where(x => x.DiscountType == DiscountType.AssignedToShipping).Select(rule => new Candidate(rule, Amount(rule, shipping))).Where(x => x.Amount > 0)]);
            result.ShippingDiscountAmount = Math.Min(shippingChosen.Sum(x => x.Amount), shipping);
            Apply(Scale(shippingChosen, result.ShippingDiscountAmount));
        }

        // 4. Order total: the discounted goods plus the shipping fee after its discount (goods only while the fee is unknown).
        var totalBase = subTotalBase - result.SubTotalDiscountAmount + Math.Max((cart.ShippingAmount ?? 0) - result.ShippingDiscountAmount, 0);
        var totalChosen = Best([.. usable.Where(x => x.DiscountType == DiscountType.AssignedToOrderTotal).Select(rule => new Candidate(rule, Amount(rule, totalBase))).Where(x => x.Amount > 0)]);
        result.OrderTotalDiscountAmount = Math.Min(totalChosen.Sum(x => x.Amount), totalBase);
        Apply(Scale(totalChosen, result.OrderTotalDiscountAmount));

        if (coupon != null && result.Succeeded)
        {
            var couponRule = usable.FirstOrDefault(x => x.Id == coupon.CartRuleId);
            // A shipping coupon stays valid while the fee is unknown (cart: applied at checkout) or free (nothing to take off).
            var pendingShipping = couponRule?.DiscountType == DiscountType.AssignedToShipping && (cart.ShippingAmount ?? 0) == 0;
            if (couponRule != null && (applied.ContainsKey(couponRule.Id) || pendingShipping))
            {
                result.CouponCode = coupon.Code;
                result.CouponId = coupon.Id;
                result.CouponDiscountType = couponRule.DiscountType;
            }
            else if (couponRule != null && !Contributes(couponRule, lines, subCategories, subTotalBase, totalBase))
            {
                result.Succeeded = false;
                result.ErrorMessage = _localizer["The coupon {0} does not apply to the products in your cart.", code];
            }
            else if (couponRule != null)
            {
                // Valid, but a better discount of the same kind already applies.
                result.Succeeded = false;
                result.CouponOutranked = true;
                result.ErrorMessage = _localizer["Your cart already gets a better discount than the coupon {0}.", code];
            }
        }

        result.AppliedDiscounts = [.. usable
            .Where(x => applied.ContainsKey(x.Id))
            .Select(x => new AppliedDiscount(x.Id, x.Name, x.DiscountType, x.IsCouponRequired ? result.CouponId : null, applied[x.Id]))];
        result.CouponRuleName = result.AppliedDiscounts.Count == 0 ? null : string.Join(", ", result.AppliedDiscounts.Select(x => x.Name));
        return result;
    }

    /// <summary>One usage per applied discount and order (what the limitations count).</summary>
    public void AddCouponUsage(long customerId, long orderId, CouponValidationResult couponValidationResult)
    {
        foreach (var discount in couponValidationResult.AppliedDiscounts)
        {
            _cartRuleUsageRepository.Add(new CartRuleUsage
            {
                UserId = customerId,
                OrderId = orderId,
                CouponId = discount.CouponId,
                CartRuleId = discount.CartRuleId
            });
        }
    }

    /// <summary>Null when the rule may be used, else the reason (for the coupon's message).</summary>
    private async Task<string> CheckRequirements(CartRule rule, long customerId, decimal subTotal)
    {
        if (rule.DiscountLimitation == DiscountLimitation.NTimesOnly)
        {
            var used = await _cartRuleUsageRepository.Query().Where(x => x.CartRuleId == rule.Id).Select(x => x.OrderId).Distinct().CountAsync();
            if (used >= rule.LimitationTimes)
            {
                return _localizer["The discount {0} has been used up.", rule.Name];
            }
        }
        else if (rule.DiscountLimitation == DiscountLimitation.NTimesPerCustomer)
        {
            var used = await _cartRuleUsageRepository.Query().Where(x => x.CartRuleId == rule.Id && x.UserId == customerId).Select(x => x.OrderId).Distinct().CountAsync();
            if (used >= rule.LimitationTimes)
            {
                return _localizer["You can use the discount {0} only {1} time(s).", rule.Name, rule.LimitationTimes];
            }
        }

        if (rule.MinOrderSubTotal is { } min && subTotal < min)
        {
            return _localizer["The discount {0} needs an order of at least {1}.", rule.Name, _currencyService.FormatCurrency(min)];
        }

        if (rule.CustomerGroups.Count > 0)
        {
            var groupIds = rule.CustomerGroups.Select(x => x.CustomerGroupId).ToList();
            if (!await _userRepository.Query().AnyAsync(u => u.Id == customerId && u.CustomerGroups.Any(x => groupIds.Contains(x.CustomerGroupId))))
            {
                return _localizer["The discount {0} is not available for your account.", rule.Name];
            }
        }

        return null;
    }

    private async Task<List<Line>> LoadLines(CartInfoForCoupon cart)
    {
        var ids = cart.Items.Select(x => x.ProductId).Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        // Variants have no categories or brand of their own: they come from the parent product.
        var parents = await _productLinkRepository.Query()
            .Where(x => ids.Contains(x.LinkedProductId) && x.LinkType == ProductLinkType.Super)
            .Select(x => new { x.LinkedProductId, x.ProductId })
            .ToListAsync();
        var allIds = ids.Concat(parents.Select(x => x.ProductId)).Distinct().ToList();
        var products = await _productRepository.Query()
            .Where(x => allIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Name, x.Price, x.BrandId, CategoryIds = x.Categories.Select(c => c.CategoryId).ToList() })
            .ToDictionaryAsync(x => x.Id);

        var lines = new List<Line>();
        foreach (var item in cart.Items.Where(x => x.Quantity > 0))
        {
            if (!products.TryGetValue(item.ProductId, out var product))
            {
                continue;
            }

            var related = new[] { product }.Concat(parents.Where(p => p.LinkedProductId == item.ProductId).Select(p => products.GetValueOrDefault(p.ProductId)).Where(p => p != null)).ToList();
            lines.Add(new Line(
                product.Id,
                product.Name,
                item.Quantity,
                item.Price ?? product.Price,
                [.. related.Select(x => x.Id)],
                [.. related.SelectMany(x => x.CategoryIds)],
                [.. related.Where(x => x.BrandId.HasValue).Select(x => x.BrandId.Value)]));
        }

        return lines;
    }

    /// <summary>Category id -> its parent id, for "apply to subcategories".</summary>
    private async Task<Dictionary<long, long?>> LoadCategoryTree() =>
        await _categoryRepository.Query().Select(x => new { x.Id, x.ParentId }).ToDictionaryAsync(x => x.Id, x => x.ParentId);

    private static bool Matches(CartRule rule, Line line, Dictionary<long, long?> tree) => rule.DiscountType switch
    {
        DiscountType.AssignedToProducts => rule.Products.Any(x => line.ProductIds.Contains(x.ProductId)),
        DiscountType.AssignedToBrands => rule.Brands.Any(x => line.BrandIds.Contains(x.BrandId)),
        DiscountType.AssignedToCategories => rule.Categories.Any(x => line.CategoryIds.Contains(x.CategoryId))
            || (rule.AppliedToSubCategories && tree != null && line.CategoryIds.Any(id => HasAncestor(id, rule.Categories.Select(c => c.CategoryId).ToHashSet(), tree))),
        _ => false
    };

    private static bool HasAncestor(long categoryId, HashSet<long> ancestors, Dictionary<long, long?> tree)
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

    /// <summary>Discount of one line: per unit on at most MaxDiscountedQuantity units, a percentage capped per line.</summary>
    private static decimal ProductDiscount(CartRule rule, Line line)
    {
        var units = Math.Min(line.Quantity, rule.MaxDiscountedQuantity ?? line.Quantity);
        if (units <= 0)
        {
            return 0;
        }

        if (!rule.UsePercentage)
        {
            return Math.Min(rule.DiscountAmount, line.UnitPrice) * units;
        }

        var amount = line.UnitPrice * units * rule.DiscountPercentage / 100;
        return rule.MaxDiscountAmount is { } max ? Math.Min(amount, max) : amount;
    }

    /// <summary>Discount of an order-total or shipping rule on <paramref name="baseAmount"/>.</summary>
    private static decimal Amount(CartRule rule, decimal baseAmount)
    {
        if (baseAmount <= 0)
        {
            return 0;
        }

        var amount = rule.UsePercentage ? baseAmount * rule.DiscountPercentage / 100 : rule.DiscountAmount;
        if (rule.UsePercentage && rule.MaxDiscountAmount is { } max)
        {
            amount = Math.Min(amount, max);
        }

        return Math.Min(amount, baseAmount);
    }

    /// <summary>The best for the shopper: the largest single discount, or all cumulative ones together.</summary>
    private static List<Candidate> Best(List<Candidate> candidates)
    {
        if (candidates.Count == 0)
        {
            return [];
        }

        var single = candidates.OrderByDescending(x => x.Amount).First();
        var cumulative = candidates.Where(x => x.Rule.IsCumulative).ToList();
        return cumulative.Sum(x => x.Amount) > single.Amount ? cumulative : [single];
    }

    /// <summary>Shares a capped total among the chosen discounts in proportion (for usage amounts).</summary>
    private static IEnumerable<Candidate> Scale(List<Candidate> chosen, decimal total)
    {
        var sum = chosen.Sum(x => x.Amount);
        return sum <= 0 ? [] : chosen.Select(x => x with { Amount = x.Amount * total / sum });
    }

    private static bool Contributes(CartRule rule, List<Line> lines, Dictionary<long, long?> tree, decimal subTotalBase, decimal totalBase) => rule.DiscountType switch
    {
        DiscountType.AssignedToOrderSubTotal => subTotalBase > 0,
        DiscountType.AssignedToOrderTotal => totalBase > 0,
        DiscountType.AssignedToShipping => true,
        _ => lines.Any(line => Matches(rule, line, tree) && ProductDiscount(rule, line) > 0)
    };
}
