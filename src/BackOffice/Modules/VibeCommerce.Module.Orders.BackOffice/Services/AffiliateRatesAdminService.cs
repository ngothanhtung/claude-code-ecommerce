using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Orders.BackOffice.ViewModels;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;

namespace VibeCommerce.Module.Orders.BackOffice.Services;

/// <summary>Sales &gt; Affiliates &gt; Tiers and Commission rules (admins only).</summary>
public interface IAffiliateRatesAdminService
{
    Task<IList<AffiliateTierItem>> GetTiers();

    Task<Result<long>> CreateTier(AffiliateTierForm form);

    Task<Result> UpdateTier(long id, AffiliateTierForm form);

    /// <summary>Its affiliates lose the tier (and are placed again from their sales).</summary>
    Task<Result> DeleteTier(long id);

    Task<IList<AffiliateRuleItem>> GetRules();

    /// <summary>Adds the rule of each target, or sets the rate of its existing rule.</summary>
    Task<Result> SaveRules(AffiliateRulesForm form);

    Task<Result> UpdateRule(long id, decimal rate);

    Task<Result> DeleteRule(long id);
}

public class AffiliateRatesAdminService(
    IRepository<AffiliateTier> tierRepository,
    IRepository<Affiliate> affiliateRepository,
    IRepository<AffiliateCommissionRule> ruleRepository,
    IRepository<Category> categoryRepository,
    IRepository<Brand> brandRepository,
    IRepository<Product> productRepository,
    IAffiliateTierService tiers,
    IAffiliateRateResolver rates) : IAffiliateRatesAdminService
{
    private const int MaxTargetsPerSave = 500;

    private readonly IRepository<AffiliateTier> _tierRepository = tierRepository;
    private readonly IRepository<Affiliate> _affiliateRepository = affiliateRepository;
    private readonly IRepository<AffiliateCommissionRule> _ruleRepository = ruleRepository;
    private readonly IRepository<Category> _categoryRepository = categoryRepository;
    private readonly IRepository<Brand> _brandRepository = brandRepository;
    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IAffiliateTierService _tiers = tiers;
    private readonly IAffiliateRateResolver _rates = rates;

    public async Task<IList<AffiliateTierItem>> GetTiers()
    {
        var affiliates = _affiliateRepository.Query().Where(a => !a.IsDeleted);
        return await _tierRepository.Query().OrderBy(x => x.MinSales).ThenBy(x => x.Id)
            .Select(x => new AffiliateTierItem
            {
                Id = x.Id,
                Name = x.Name,
                Rate = x.Rate,
                MinSales = x.MinSales,
                Description = x.Description,
                AffiliateCount = affiliates.Count(a => a.TierId == x.Id)
            })
            .ToListAsync();
    }

    private async Task<Result> ValidateTier(AffiliateTierForm form, long? id)
    {
        if (form == null || string.IsNullOrWhiteSpace(form.Name))
        {
            return Result.Fail("Nhập tên hạng.");
        }

        if (form.Rate is < 0 or > 100)
        {
            return Result.Fail("Tỷ lệ hoa hồng phải từ 0 đến 100%.");
        }

        if (form.MinSales < 0)
        {
            return Result.Fail("Doanh số tối thiểu không được âm.");
        }

        var name = form.Name.Trim().ToLower();
        if (await _tierRepository.Query().AnyAsync(x => x.Name.ToLower() == name && x.Id != id))
        {
            return Result.Fail($"Đã có hạng “{form.Name.Trim()}”.");
        }

        if (await _tierRepository.Query().AnyAsync(x => x.MinSales == form.MinSales && x.Id != id))
        {
            return Result.Fail("Đã có hạng khác với cùng doanh số tối thiểu.");
        }

        return Result.Ok();
    }

    private static void Apply(AffiliateTier tier, AffiliateTierForm form)
    {
        tier.Name = form.Name.Trim();
        tier.Rate = Math.Round(form.Rate, 2);
        tier.MinSales = form.MinSales;
        tier.Description = string.IsNullOrWhiteSpace(form.Description) ? null : form.Description.Trim()[..Math.Min(form.Description.Trim().Length, 1000)];
        tier.LatestUpdatedOn = DateTimeOffset.UtcNow;
    }

    public async Task<Result<long>> CreateTier(AffiliateTierForm form)
    {
        var validation = await ValidateTier(form, null);
        if (!validation.Success)
        {
            return Result.Fail<long>(validation.Error);
        }

        var tier = new AffiliateTier();
        Apply(tier, form);
        _tierRepository.Add(tier);
        await _tierRepository.SaveChangesAsync();
        await _tiers.RefreshAll();
        return Result.Ok(tier.Id);
    }

    public async Task<Result> UpdateTier(long id, AffiliateTierForm form)
    {
        var tier = await _tierRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (tier == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        var validation = await ValidateTier(form, id);
        if (!validation.Success)
        {
            return validation;
        }

        Apply(tier, form);
        await _tierRepository.SaveChangesAsync();
        await _tiers.RefreshAll();
        return Result.Ok();
    }

    public async Task<Result> DeleteTier(long id)
    {
        var tier = await _tierRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (tier == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        // Locked affiliates keep no tier rather than a deleted one (the foreign key sets it to null).
        _tierRepository.Remove(tier);
        await _tierRepository.SaveChangesAsync();
        await _tiers.RefreshAll();
        return Result.Ok();
    }

    public async Task<IList<AffiliateRuleItem>> GetRules() =>
        [.. (await _rates.ListRules()).Select(x => new AffiliateRuleItem(x.Id, (int)x.TargetType, x.TargetId, x.Name, x.IsPublished, x.Rate))];

    public async Task<Result> SaveRules(AffiliateRulesForm form)
    {
        if (form == null || !Enum.IsDefined(typeof(AffiliateCommissionTarget), form.TargetType))
        {
            return Result.Fail("Loại quy tắc không hợp lệ.");
        }

        if (form.Rate is < 0 or > 100)
        {
            return Result.Fail("Tỷ lệ hoa hồng phải từ 0 đến 100%.");
        }

        var ids = form.TargetIds?.Where(x => x > 0).Distinct().ToList() ?? [];
        if (ids.Count == 0)
        {
            return Result.Fail("Chọn ít nhất một mục.");
        }

        if (ids.Count > MaxTargetsPerSave)
        {
            return Result.Fail($"Mỗi lần chỉ thêm được tối đa {MaxTargetsPerSave} mục.");
        }

        var type = (AffiliateCommissionTarget)form.TargetType;
        var found = type switch
        {
            AffiliateCommissionTarget.Category => await _categoryRepository.Query().Where(x => ids.Contains(x.Id) && !x.IsDeleted).Select(x => x.Id).ToListAsync(),
            AffiliateCommissionTarget.Brand => await _brandRepository.Query().Where(x => ids.Contains(x.Id) && !x.IsDeleted).Select(x => x.Id).ToListAsync(),
            _ => await _productRepository.Query().Where(x => ids.Contains(x.Id) && !x.IsDeleted).Select(x => x.Id).ToListAsync()
        };
        if (found.Count != ids.Count)
        {
            return Result.Fail("Có mục đã chọn không còn tồn tại.");
        }

        var rate = Math.Round(form.Rate, 2);
        var now = DateTimeOffset.UtcNow;
        var existing = await _ruleRepository.Query().Where(x => x.TargetType == type && ids.Contains(x.TargetId)).ToDictionaryAsync(x => x.TargetId);
        foreach (var id in ids)
        {
            if (existing.TryGetValue(id, out var rule))
            {
                rule.Rate = rate;
                rule.LatestUpdatedOn = now;
            }
            else
            {
                _ruleRepository.Add(new AffiliateCommissionRule { TargetType = type, TargetId = id, Rate = rate });
            }
        }

        await _ruleRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> UpdateRule(long id, decimal rate)
    {
        var rule = await _ruleRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (rule == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (rate is < 0 or > 100)
        {
            return Result.Fail("Tỷ lệ hoa hồng phải từ 0 đến 100%.");
        }

        rule.Rate = Math.Round(rate, 2);
        rule.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _ruleRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> DeleteRule(long id)
    {
        var rule = await _ruleRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (rule == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        _ruleRepository.Remove(rule);
        await _ruleRepository.SaveChangesAsync();
        return Result.Ok();
    }
}
