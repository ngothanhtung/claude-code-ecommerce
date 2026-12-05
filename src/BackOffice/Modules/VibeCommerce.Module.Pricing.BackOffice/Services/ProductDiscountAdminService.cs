using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Pricing.BackOffice.ViewModels;
using VibeCommerce.Module.Pricing.Models;
using VibeCommerce.Module.Pricing.Services;

namespace VibeCommerce.Module.Pricing.BackOffice.Services;

/// <summary>
/// The products/categories/brands discounts reaching products (the product detail and list of the back office),
/// matched and computed with the cart's rules (<see cref="CartRuleMatching"/>).
/// </summary>
public interface IProductDiscountAdminService
{
    /// <summary>Every discount targeting the product, whatever its status; null when there is no such product.</summary>
    Task<ProductDiscountInfo> GetForProduct(long productId);

    /// <summary>Counts and the automatic discount now, for a page of products.</summary>
    Task<IList<ProductDiscountSummary>> GetSummaries(IReadOnlyCollection<long> productIds);

    /// <summary>Every "assigned to products" discount, saying whether it lists the product; null when there is no such product.</summary>
    Task<IList<ProductDiscountOption>> GetAssignable(long productId);

    /// <summary>
    /// Makes exactly these "assigned to products" discounts list the product (the others stop listing it). Fails for
    /// other discount types and when a discount would be left without products.
    /// </summary>
    Task<Result> SetAssigned(long productId, IReadOnlyCollection<long> cartRuleIds);
}

public class ProductDiscountAdminService(
    IRepository<CartRule> cartRuleRepository,
    IRepository<CartRuleUsage> cartRuleUsageRepository,
    IRepository<Product> productRepository,
    IRepository<ProductLink> productLinkRepository,
    IRepository<Category> categoryRepository,
    IProductPricingService productPricingService) : IProductDiscountAdminService
{
    private readonly IRepository<CartRule> _cartRuleRepository = cartRuleRepository;
    private readonly IRepository<CartRuleUsage> _cartRuleUsageRepository = cartRuleUsageRepository;
    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IRepository<ProductLink> _productLinkRepository = productLinkRepository;
    private readonly IRepository<Category> _categoryRepository = categoryRepository;
    private readonly IProductPricingService _productPricingService = productPricingService;

    /// <summary>What a product can match: itself and its parent (variants), their categories and brands.</summary>
    private sealed record Target(long ProductId, HashSet<long> ProductIds, HashSet<long> CategoryIds, HashSet<long> BrandIds, Dictionary<long, string> ProductNames);

    public async Task<ProductDiscountInfo> GetForProduct(long productId) => (await Compute([productId])).GetValueOrDefault(productId);

    public async Task<IList<ProductDiscountSummary>> GetSummaries(IReadOnlyCollection<long> productIds)
    {
        var infos = await Compute([.. productIds.Distinct().Take(200)]);
        return [.. infos.Values.Select(info => new ProductDiscountSummary(
            info.ProductId,
            info.Discounts.Count(x => x.Status == ProductDiscountStatus.Active),
            info.Discounts.Count(x => x.Status == ProductDiscountStatus.Active && x.IsConditional),
            info.Discounts.Count(x => x.Status == ProductDiscountStatus.Scheduled),
            info.MinPrice,
            info.MaxPrice,
            info.AutomaticAtMinPrice,
            info.AutomaticAtMaxPrice,
            [.. info.Discounts.Where(x => x.Status == ProductDiscountStatus.Active).Select(x => x.Name)]))];
    }

    public async Task<IList<ProductDiscountOption>> GetAssignable(long productId)
    {
        if (!await _productRepository.Query().AnyAsync(x => x.Id == productId && !x.IsDeleted))
        {
            return null;
        }

        var rules = await _cartRuleRepository.Query()
            .Where(x => x.DiscountType == DiscountType.AssignedToProducts)
            .Select(x => new
            {
                Rule = x,
                ProductCount = x.Products.Count,
                Assigned = x.Products.Any(p => p.ProductId == productId),
                CouponCode = x.IsCouponRequired ? x.Coupons.Select(c => c.Code).FirstOrDefault() : null
            })
            .ToListAsync();
        var usage = await UsageCounts([.. rules.Select(x => x.Rule.Id)]);
        var now = DateTimeOffset.UtcNow;
        return [.. rules
            .Select(x => new ProductDiscountOption(
                x.Rule.Id,
                x.Rule.Name,
                StatusOf(x.Rule, usage.GetValueOrDefault(x.Rule.Id), now),
                x.Rule.UsePercentage,
                x.Rule.DiscountPercentage,
                x.Rule.DiscountAmount,
                x.Rule.MaxDiscountAmount,
                x.CouponCode,
                x.Rule.StartOn,
                x.Rule.EndOn,
                x.ProductCount,
                x.Assigned))
            .OrderBy(x => x.Status)
            .ThenBy(x => x.Name)];
    }

    public async Task<Result> SetAssigned(long productId, IReadOnlyCollection<long> cartRuleIds)
    {
        if (!await _productRepository.Query().AnyAsync(x => x.Id == productId && !x.IsDeleted))
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        var wanted = cartRuleIds.ToHashSet();
        var rules = await _cartRuleRepository.Query()
            .Include(x => x.Products)
            .Where(x => wanted.Contains(x.Id) || x.Products.Any(p => p.ProductId == productId))
            .ToListAsync();
        if (wanted.Except(rules.Select(x => x.Id)).Any())
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        var otherType = rules.FirstOrDefault(x => wanted.Contains(x.Id) && x.DiscountType != DiscountType.AssignedToProducts);
        if (otherType != null)
        {
            return Result.Fail($"Giảm giá \"{otherType.Name}\" không phải loại \"Giảm cho sản phẩm\": nó áp dụng theo danh mục, thương hiệu hoặc đơn hàng, không chọn từng sản phẩm.");
        }

        foreach (var rule in rules.Where(x => x.DiscountType == DiscountType.AssignedToProducts))
        {
            var link = rule.Products.FirstOrDefault(p => p.ProductId == productId);
            if (wanted.Contains(rule.Id) && link == null)
            {
                rule.Products.Add(new CartRuleProduct { CartRuleId = rule.Id, ProductId = productId });
            }
            else if (!wanted.Contains(rule.Id) && link != null)
            {
                if (rule.Products.Count == 1)
                {
                    return Result.Fail($"Giảm giá \"{rule.Name}\" chỉ còn sản phẩm này. Hãy tắt hoặc xoá giảm giá đó thay vì bỏ sản phẩm.");
                }

                rule.Products.Remove(link);
            }
        }

        await _cartRuleRepository.SaveChangesAsync();
        return Result.Ok();
    }

    private async Task<Dictionary<long, int>> UsageCounts(List<long> ruleIds) =>
        (await _cartRuleUsageRepository.Query()
            .Where(x => ruleIds.Contains(x.CartRuleId))
            .Select(x => new { x.CartRuleId, x.OrderId })
            .Distinct()
            .ToListAsync())
            .GroupBy(x => x.CartRuleId)
            .ToDictionary(x => x.Key, x => x.Count());

    private async Task<Dictionary<long, ProductDiscountInfo>> Compute(IReadOnlyCollection<long> productIds)
    {
        var targets = await LoadTargets(productIds);
        if (targets.Count == 0)
        {
            return [];
        }

        var prices = await new SellingPrices(_productRepository, _productLinkRepository, _productPricingService).Load([.. targets.Keys]);
        var rules = await _cartRuleRepository.Query()
            .Where(x => x.DiscountType == DiscountType.AssignedToProducts || x.DiscountType == DiscountType.AssignedToCategories || x.DiscountType == DiscountType.AssignedToBrands)
            .Include(x => x.Products)
            .Include(x => x.Categories).ThenInclude(x => x.Category)
            .Include(x => x.Brands).ThenInclude(x => x.Brand)
            .Include(x => x.CustomerGroups).ThenInclude(x => x.CustomerGroup)
            .Include(x => x.Coupons)
            .AsSplitQuery()
            .ToListAsync();
        var tree = rules.Any(x => x.DiscountType == DiscountType.AssignedToCategories && x.AppliedToSubCategories)
            ? await _categoryRepository.Query().Select(x => new { x.Id, x.ParentId }).ToDictionaryAsync(x => x.Id, x => x.ParentId)
            : null;
        var usage = await UsageCounts([.. rules.Select(x => x.Id)]);
        var now = DateTimeOffset.UtcNow;

        var result = new Dictionary<long, ProductDiscountInfo>();
        foreach (var target in targets.Values)
        {
            if (!prices.TryGetValue(target.ProductId, out var price))
            {
                continue;
            }

            var matching = rules.Where(rule => CartRuleMatching.Matches(rule, target.ProductIds, target.CategoryIds, target.BrandIds, tree)).ToList();
            var status = matching.ToDictionary(x => x.Id, rule => StatusOf(rule, usage.GetValueOrDefault(rule.Id), now));
            var automatic = matching.Where(x => status[x.Id] == ProductDiscountStatus.Active && !IsConditional(x)).ToList();
            var bestAtMin = Best(automatic, price.MinPrice);
            var bestAtMax = Best(automatic, price.MaxPrice);
            var applied = bestAtMin.Select(x => x.Rule.Id).Concat(bestAtMax.Select(x => x.Rule.Id)).ToHashSet();

            var rows = matching
                .Select(rule => ToRow(rule, target, status[rule.Id], usage.GetValueOrDefault(rule.Id), price, tree, applied.Contains(rule.Id)))
                .OrderBy(x => x.Status)
                .ThenByDescending(x => x.IsApplied)
                .ThenBy(x => x.Name)
                .ToList();
            result[target.ProductId] = new ProductDiscountInfo(
                target.ProductId,
                price.MinPrice,
                price.MaxPrice,
                price.VariantCount,
                price.OnSale,
                rows,
                Math.Min(bestAtMin.Sum(x => x.Amount), price.MinPrice),
                Math.Min(bestAtMax.Sum(x => x.Amount), price.MaxPrice));
        }

        return result;
    }

    private async Task<Dictionary<long, Target>> LoadTargets(IReadOnlyCollection<long> productIds)
    {
        var ids = productIds.ToList();
        var parents = await _productLinkRepository.Query()
            .Where(x => ids.Contains(x.LinkedProductId) && x.LinkType == ProductLinkType.Super)
            .Select(x => new { VariantId = x.LinkedProductId, ParentId = x.ProductId })
            .ToListAsync();
        var allIds = ids.Concat(parents.Select(x => x.ParentId)).Distinct().ToList();
        var products = await _productRepository.Query()
            .Where(x => allIds.Contains(x.Id) && !x.IsDeleted)
            .Select(x => new { x.Id, x.Name, x.BrandId, CategoryIds = x.Categories.Select(c => c.CategoryId).ToList() })
            .ToDictionaryAsync(x => x.Id);

        var targets = new Dictionary<long, Target>();
        foreach (var id in ids.Where(products.ContainsKey))
        {
            var related = new[] { products[id] }
                .Concat(parents.Where(p => p.VariantId == id).Select(p => products.GetValueOrDefault(p.ParentId)).Where(p => p != null))
                .ToList();
            targets[id] = new Target(
                id,
                [.. related.Select(x => x.Id)],
                [.. related.SelectMany(x => x.CategoryIds)],
                [.. related.Where(x => x.BrandId.HasValue).Select(x => x.BrandId.Value)],
                related.ToDictionary(x => x.Id, x => x.Name));
        }

        return targets;
    }

    private static ProductDiscountStatus StatusOf(CartRule rule, int used, DateTimeOffset now) =>
        !rule.IsActive ? ProductDiscountStatus.Disabled
        : rule.EndOn is { } end && end <= now ? ProductDiscountStatus.Expired
        : rule.StartOn is { } start && start > now ? ProductDiscountStatus.Scheduled
        : rule.DiscountLimitation == DiscountLimitation.NTimesOnly && used >= rule.LimitationTimes ? ProductDiscountStatus.UsedUp
        : ProductDiscountStatus.Active;

    /// <summary>Not every shopper gets it: a coupon, customer groups or a minimum order are required.</summary>
    private static bool IsConditional(CartRule rule) => rule.IsCouponRequired || rule.CustomerGroups.Count > 0 || rule.MinOrderSubTotal is > 0;

    private static List<(CartRule Rule, decimal Amount)> Best(List<CartRule> rules, decimal price) =>
        CartRuleMatching.Best(
            [.. rules.Select(rule => (Rule: rule, Amount: CartRuleMatching.ProductDiscount(rule, price, 1))).Where(x => x.Amount > 0)],
            x => x.Rule,
            x => x.Amount);

    private static ProductDiscountRow ToRow(CartRule rule, Target target, ProductDiscountStatus status, int used, SellingPrice price, Dictionary<long, long?> tree, bool applied)
    {
        var (matchedBy, matchedName, viaSubCategory) = rule.DiscountType switch
        {
            DiscountType.AssignedToProducts => ("product", target.ProductNames.GetValueOrDefault(rule.Products.Select(x => x.ProductId).First(target.ProductIds.Contains)), false),
            DiscountType.AssignedToBrands => ("brand", rule.Brands.First(x => target.BrandIds.Contains(x.BrandId)).Brand?.Name, false),
            _ => CategoryMatch(rule, target, tree)
        };

        return new ProductDiscountRow(
            rule.Id,
            rule.Name,
            rule.DiscountType,
            status,
            matchedBy,
            matchedName,
            viaSubCategory,
            rule.UsePercentage,
            rule.DiscountPercentage,
            rule.DiscountAmount,
            rule.MaxDiscountAmount,
            rule.MaxDiscountedQuantity,
            rule.IsCumulative,
            rule.IsCouponRequired ? rule.Coupons.FirstOrDefault()?.Code : null,
            [.. rule.CustomerGroups.Select(x => x.CustomerGroup?.Name).Where(x => x != null).Order()],
            rule.MinOrderSubTotal,
            rule.DiscountLimitation,
            rule.LimitationTimes,
            used,
            rule.StartOn,
            rule.EndOn,
            CartRuleMatching.ProductDiscount(rule, price.MinPrice, 1),
            CartRuleMatching.ProductDiscount(rule, price.MaxPrice, 1),
            IsConditional(rule),
            applied);
    }

    private static (string, string, bool) CategoryMatch(CartRule rule, Target target, Dictionary<long, long?> tree)
    {
        var categoryId = CartRuleMatching.MatchedRuleCategory(rule, target.CategoryIds, tree);
        var name = rule.Categories.FirstOrDefault(x => x.CategoryId == categoryId)?.Category?.Name;
        return ("category", name, categoryId is { } id && !target.CategoryIds.Contains(id));
    }
}
