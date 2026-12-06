using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Orders.Services;

/// <summary>A commission percent and where it came from.</summary>
public sealed record AffiliateLineRate(decimal Rate, AffiliateRateSource Source, string SourceName);

/// <summary>A category / brand / product rule with the name of its target (rules of deleted targets are left out).</summary>
public sealed record AffiliateRateRule(long Id, AffiliateCommissionTarget TargetType, long TargetId, string Name, string Slug, bool IsPublished, decimal Rate);

/// <summary>
/// The percent each product earns an affiliate: a rule of the product (or of the parent of a variant), else of its
/// nearest category (subcategories inherit; the higher rate when two categories are as near), else of its brand, else the
/// affiliate's base rate (its own, its tier's, else the default).
/// </summary>
public interface IAffiliateRateResolver
{
    /// <summary>The affiliate's rate for products without a rule.</summary>
    AffiliateLineRate BaseRate(Affiliate affiliate, AffiliateSettings settings);

    /// <summary>Rate per product id (products not found get <paramref name="baseRate"/>).</summary>
    Task<IReadOnlyDictionary<long, AffiliateLineRate>> Resolve(IReadOnlyCollection<long> productIds, AffiliateLineRate baseRate);

    /// <summary>Every rule with its target's name, by type then name.</summary>
    Task<IList<AffiliateRateRule>> ListRules();
}

public class AffiliateRateResolver(
    IRepository<AffiliateCommissionRule> ruleRepository,
    IRepository<Product> productRepository,
    IRepository<ProductLink> productLinkRepository,
    IRepository<Category> categoryRepository,
    IRepository<Brand> brandRepository) : IAffiliateRateResolver
{
    private readonly IRepository<AffiliateCommissionRule> _ruleRepository = ruleRepository;
    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IRepository<ProductLink> _productLinkRepository = productLinkRepository;
    private readonly IRepository<Category> _categoryRepository = categoryRepository;
    private readonly IRepository<Brand> _brandRepository = brandRepository;

    public AffiliateLineRate BaseRate(Affiliate affiliate, AffiliateSettings settings)
    {
        if (affiliate?.CommissionRate != null)
        {
            return new AffiliateLineRate(affiliate.CommissionRate.Value, AffiliateRateSource.Affiliate, null);
        }

        if (affiliate?.Tier != null)
        {
            return new AffiliateLineRate(affiliate.Tier.Rate, AffiliateRateSource.Tier, affiliate.Tier.Name);
        }

        return new AffiliateLineRate(settings.DefaultCommissionRate, AffiliateRateSource.Default, null);
    }

    public async Task<IReadOnlyDictionary<long, AffiliateLineRate>> Resolve(IReadOnlyCollection<long> productIds, AffiliateLineRate baseRate)
    {
        var ids = productIds.Distinct().ToList();
        var result = ids.ToDictionary(x => x, _ => baseRate);
        var rules = await _ruleRepository.Query().AsNoTracking().ToListAsync();
        if (ids.Count == 0 || rules.Count == 0)
        {
            return result;
        }

        // Variants have no categories or brand of their own: they come from the parent product.
        var parents = await _productLinkRepository.Query()
            .Where(x => ids.Contains(x.LinkedProductId) && x.LinkType == ProductLinkType.Super)
            .Select(x => new { x.LinkedProductId, x.ProductId })
            .ToListAsync();
        var allIds = ids.Concat(parents.Select(x => x.ProductId)).Distinct().ToList();
        var products = await _productRepository.Query()
            .Where(x => allIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Name, x.BrandId, CategoryIds = x.Categories.Select(c => c.CategoryId).ToList() })
            .ToDictionaryAsync(x => x.Id);
        var productRules = rules.Where(x => x.TargetType == AffiliateCommissionTarget.Product).ToDictionary(x => x.TargetId);
        var categoryRules = rules.Where(x => x.TargetType == AffiliateCommissionTarget.Category).ToDictionary(x => x.TargetId);
        var brandRules = rules.Where(x => x.TargetType == AffiliateCommissionTarget.Brand).ToDictionary(x => x.TargetId);
        var categories = categoryRules.Count == 0 ? [] : await _categoryRepository.Query()
            .Select(x => new { x.Id, x.ParentId, x.Name })
            .ToDictionaryAsync(x => x.Id, x => (x.ParentId, x.Name));
        var brandNames = brandRules.Count == 0 ? [] : await _brandRepository.Query()
            .Where(x => brandRules.Keys.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.Name);

        foreach (var id in ids)
        {
            if (!products.TryGetValue(id, out var product))
            {
                continue;
            }

            var related = new[] { product }
                .Concat(parents.Where(p => p.LinkedProductId == id).Select(p => products.GetValueOrDefault(p.ProductId)).Where(p => p != null))
                .ToList();

            var byProduct = related.FirstOrDefault(p => productRules.ContainsKey(p.Id));
            if (byProduct != null)
            {
                result[id] = new AffiliateLineRate(productRules[byProduct.Id].Rate, AffiliateRateSource.Product, byProduct.Name);
                continue;
            }

            var byCategory = NearestCategoryRule(related.SelectMany(p => p.CategoryIds).Distinct(), categoryRules, categories);
            if (byCategory != null)
            {
                result[id] = byCategory;
                continue;
            }

            var brandId = related.Select(p => p.BrandId).FirstOrDefault(b => b.HasValue && brandRules.ContainsKey(b.Value));
            if (brandId != null)
            {
                result[id] = new AffiliateLineRate(brandRules[brandId.Value].Rate, AffiliateRateSource.Brand, brandNames.GetValueOrDefault(brandId.Value));
            }
        }

        return result;
    }

    /// <summary>The rule of the nearest category (the product's own, then their parents…); the higher rate between equals.</summary>
    private static AffiliateLineRate NearestCategoryRule(IEnumerable<long> categoryIds, IReadOnlyDictionary<long, AffiliateCommissionRule> rules,
        IReadOnlyDictionary<long, (long? ParentId, string Name)> tree)
    {
        if (rules.Count == 0)
        {
            return null;
        }

        AffiliateLineRate best = null;
        var bestDepth = int.MaxValue;
        foreach (var start in categoryIds)
        {
            long? current = start;
            var visited = new HashSet<long>();
            for (var depth = 0; current.HasValue && depth <= bestDepth && visited.Add(current.Value); depth++)
            {
                if (rules.TryGetValue(current.Value, out var rule))
                {
                    if (depth < bestDepth || rule.Rate > best.Rate)
                    {
                        best = new AffiliateLineRate(rule.Rate, AffiliateRateSource.Category, tree.TryGetValue(current.Value, out var node) ? node.Name : null);
                        bestDepth = depth;
                    }

                    break;
                }

                current = tree.TryGetValue(current.Value, out var parent) ? parent.ParentId : null;
            }
        }

        return best;
    }

    public async Task<IList<AffiliateRateRule>> ListRules()
    {
        var rules = await _ruleRepository.Query().AsNoTracking().ToListAsync();
        if (rules.Count == 0)
        {
            return [];
        }

        IEnumerable<long> Ids(AffiliateCommissionTarget type) => rules.Where(x => x.TargetType == type).Select(x => x.TargetId);
        var categoryIds = Ids(AffiliateCommissionTarget.Category).ToList();
        var brandIds = Ids(AffiliateCommissionTarget.Brand).ToList();
        var productIds = Ids(AffiliateCommissionTarget.Product).ToList();
        var categories = await _categoryRepository.Query().Where(x => categoryIds.Contains(x.Id) && !x.IsDeleted)
            .Select(x => new { x.Id, x.Name, x.Slug, x.IsPublished }).ToDictionaryAsync(x => x.Id, x => (x.Name, x.Slug, x.IsPublished));
        var brands = await _brandRepository.Query().Where(x => brandIds.Contains(x.Id) && !x.IsDeleted)
            .Select(x => new { x.Id, x.Name, x.Slug, x.IsPublished }).ToDictionaryAsync(x => x.Id, x => (x.Name, x.Slug, x.IsPublished));
        var products = await _productRepository.Query().Where(x => productIds.Contains(x.Id) && !x.IsDeleted)
            .Select(x => new { x.Id, x.Name, x.Slug, x.IsPublished }).ToDictionaryAsync(x => x.Id, x => (x.Name, x.Slug, x.IsPublished));

        var list = new List<AffiliateRateRule>();
        foreach (var rule in rules)
        {
            var targets = rule.TargetType switch
            {
                AffiliateCommissionTarget.Category => categories,
                AffiliateCommissionTarget.Brand => brands,
                _ => products
            };
            if (targets.TryGetValue(rule.TargetId, out var target))
            {
                list.Add(new AffiliateRateRule(rule.Id, rule.TargetType, rule.TargetId, target.Name, target.Slug, target.IsPublished, rule.Rate));
            }
        }

        return [.. list.OrderBy(x => x.TargetType).ThenBy(x => x.Name)];
    }
}
