using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Pricing.BackOffice.ViewModels;
using VibeCommerce.Module.Pricing.Models;

namespace VibeCommerce.Module.Pricing.BackOffice.Services;

/// <summary>Cart rules (discounts, with an optional coupon and product restriction) and their usage history.</summary>
public interface ICartRuleAdminService
{
    SmartTableResult<CartRuleListItem> GetGrid(SmartTableParam param);

    Task<CartRuleForm> Get(long id);

    /// <summary>Creates the rule and returns its id.</summary>
    Task<long> Create(CartRuleForm model);

    Task<Result> Update(long id, CartRuleForm model);

    /// <summary>Fails when the rule has been used by an order.</summary>
    Task<Result> Delete(long id);

    SmartTableResult<CartRuleUsageListItem> GetUsageGrid(SmartTableParam param);
}

public class CartRuleAdminService(IRepository<CartRule> cartRuleRepository, IRepository<CartRuleUsage> cartRuleUsageRepository) : ICartRuleAdminService
{
    private readonly IRepository<CartRule> _cartRuleRepository = cartRuleRepository;
    private readonly IRepository<CartRuleUsage> _cartRuleUsageRepository = cartRuleUsageRepository;

    public SmartTableResult<CartRuleListItem> GetGrid(SmartTableParam param) =>
        _cartRuleRepository.Query().ToSmartTableResult(param, x => new CartRuleListItem(x.Id, x.Name, x.StartOn, x.EndOn, x.IsActive));

    public async Task<CartRuleForm> Get(long id)
    {
        var cartRule = await _cartRuleRepository.Query()
            .Include(x => x.Coupons)
            .Include(x => x.Products).ThenInclude(p => p.Product)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (cartRule == null)
        {
            return null;
        }

        return new CartRuleForm
        {
            Id = cartRule.Id,
            Name = cartRule.Name,
            Description = cartRule.Description,
            IsActive = cartRule.IsActive,
            StartOn = cartRule.StartOn,
            EndOn = cartRule.EndOn,
            IsCouponRequired = cartRule.IsCouponRequired,
            RuleToApply = cartRule.RuleToApply,
            DiscountAmount = cartRule.DiscountAmount,
            DiscountStep = cartRule.DiscountStep,
            MaxDiscountAmount = cartRule.MaxDiscountAmount,
            UsageLimitPerCoupon = cartRule.UsageLimitPerCoupon,
            UsageLimitPerCustomer = cartRule.UsageLimitPerCustomer,
            CouponCode = cartRule.IsCouponRequired ? cartRule.Coupons.FirstOrDefault()?.Code : null,
            Products = [.. cartRule.Products.Select(x => new CartRuleProductVm { Id = x.ProductId, Name = x.Product.Name, IsPublished = x.Product.IsPublished })]
        };
    }

    public async Task<long> Create(CartRuleForm model)
    {
        var cartRule = new CartRule();
        Apply(model, cartRule);

        if (model.IsCouponRequired && !string.IsNullOrWhiteSpace(model.CouponCode))
        {
            cartRule.Coupons.Add(new Coupon { CartRule = cartRule, Code = model.CouponCode });
        }

        foreach (var item in model.Products)
        {
            cartRule.Products.Add(new CartRuleProduct { CartRule = cartRule, ProductId = item.Id });
        }

        _cartRuleRepository.Add(cartRule);
        await _cartRuleRepository.SaveChangesAsync();
        return cartRule.Id;
    }

    public async Task<Result> Update(long id, CartRuleForm model)
    {
        var cartRule = await _cartRuleRepository.Query()
            .Include(x => x.Coupons)
            .Include(x => x.Products)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (cartRule == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        Apply(model, cartRule);

        if (model.IsCouponRequired && !string.IsNullOrWhiteSpace(model.CouponCode))
        {
            var coupon = cartRule.Coupons.FirstOrDefault();
            if (coupon == null)
            {
                cartRule.Coupons.Add(new Coupon { CartRule = cartRule, Code = model.CouponCode });
            }
            else
            {
                coupon.Code = model.CouponCode;
            }
        }

        foreach (var item in model.Products.Where(item => cartRule.Products.All(x => x.ProductId != item.Id)))
        {
            cartRule.Products.Add(new CartRuleProduct { CartRule = cartRule, ProductId = item.Id });
        }

        var keptProductIds = model.Products.Select(x => x.Id).ToHashSet();
        foreach (var removed in cartRule.Products.Where(x => !keptProductIds.Contains(x.ProductId)).ToList())
        {
            removed.CartRule = null;
            cartRule.Products.Remove(removed);
        }

        await _cartRuleRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> Delete(long id)
    {
        var cartRule = await _cartRuleRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (cartRule == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        try
        {
            _cartRuleRepository.Remove(cartRule);
            await _cartRuleRepository.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Result.Fail($"The cart rule {cartRule.Name} can't not be deleted because it has been used");
        }

        return Result.Ok();
    }

    public SmartTableResult<CartRuleUsageListItem> GetUsageGrid(SmartTableParam param)
    {
        var query = _cartRuleUsageRepository.Query();

        var search = param.ReadFilter<CartRuleUsageGridSearch>();
        if (!string.IsNullOrWhiteSpace(search.RuleName))
        {
            query = query.WhereContainsText(x => x.CartRule.Name, search.RuleName);
        }

        if (!string.IsNullOrWhiteSpace(search.CouponCode))
        {
            query = query.WhereContainsText(x => x.Coupon.Code, search.CouponCode);
        }

        if (!string.IsNullOrWhiteSpace(search.FullName))
        {
            query = query.WhereContainsText(x => x.User.FullName, search.FullName);
        }

        if (search.CreatedOn?.Before is { } before)
        {
            query = query.Where(x => x.CreatedOn <= before);
        }

        if (search.CreatedOn?.After is { } after)
        {
            query = query.Where(x => x.CreatedOn >= after);
        }

        return query.ToSmartTableResult(param,
            x => new CartRuleUsageListItem(x.Id, x.CartRuleId, x.CartRule.Name, x.UserId, x.User.FullName, x.Coupon.Code, x.OrderId, x.CreatedOn));
    }

    private static void Apply(CartRuleForm model, CartRule cartRule)
    {
        cartRule.Name = model.Name;
        cartRule.Description = model.Description;
        cartRule.IsActive = model.IsActive;
        cartRule.StartOn = model.StartOn;
        cartRule.EndOn = model.EndOn;
        cartRule.IsCouponRequired = model.IsCouponRequired;
        cartRule.RuleToApply = model.RuleToApply;
        cartRule.DiscountAmount = model.DiscountAmount;
        cartRule.DiscountStep = model.DiscountStep;
        cartRule.MaxDiscountAmount = model.MaxDiscountAmount;
        cartRule.UsageLimitPerCoupon = model.UsageLimitPerCoupon;
        cartRule.UsageLimitPerCustomer = model.UsageLimitPerCustomer;
    }
}
