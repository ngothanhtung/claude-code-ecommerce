using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MockQueryable.Moq;
using Moq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Pricing.BackOffice.Services;
using VibeCommerce.Module.Pricing.BackOffice.ViewModels;
using VibeCommerce.Module.Pricing.Models;
using Xunit;

namespace VibeCommerce.Module.Pricing.Tests.Services;

public class ProductDiscountAdminServiceTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    private static Mock<IRepository<T>> Repo<T>(params T[] items) where T : class, IEntityWithTypedId<long>
    {
        var repo = new Mock<IRepository<T>>();
        repo.Setup(r => r.Query()).Returns(new List<T>(items).BuildMock());
        return repo;
    }

    private static T WithId<T>(T entity, long id) where T : EntityBaseWithTypedId<long>
    {
        typeof(EntityBaseWithTypedId<long>).GetProperty(nameof(EntityBaseWithTypedId<long>.Id))!.SetValue(entity, id);
        return entity;
    }

    private static CartRule Rule(long id, string name, DiscountType type, bool cumulative = false, decimal percent = 0, decimal amount = 0)
        => WithId(new CartRule { Name = name, IsActive = true, DiscountType = type, IsCumulative = cumulative, UsePercentage = percent > 0, DiscountPercentage = percent, DiscountAmount = amount }, id);

    /// <summary>
    /// "Women" (1) > "Skirts" (2); brand 5; product 10 in Skirts with brand 5, sold as variants 11 (200) and 12 (300).
    /// Discounts: A 10% on Women with subcategories (cumulative), B 50 off brand 5 (cumulative), C 20% on product 10
    /// with a coupon, D 30% on product 10 starting tomorrow, E 5% on Skirts used up, F on another brand.
    /// </summary>
    private static ProductDiscountAdminService CreateService()
    {
        var women = WithId(new Category { Name = "Women" }, 1);
        var skirts = WithId(new Category { Name = "Skirts", ParentId = 1 }, 2);
        var brand = WithId(new Brand { Name = "Silk" }, 5);
        var parent = WithId(new Product { Name = "Skirt", Price = 200, BrandId = 5 }, 10);
        parent.AddCategory(new ProductCategory { CategoryId = 2, ProductId = 10 });
        var small = WithId(new Product { Name = "Skirt S", Price = 200 }, 11);
        var large = WithId(new Product { Name = "Skirt L", Price = 300 }, 12);
        var links = new[] { small, large }.Select(v => new ProductLink { ProductId = 10, Product = parent, LinkedProductId = v.Id, LinkedProduct = v, LinkType = ProductLinkType.Super }).ToArray();

        var a = Rule(1, "A women", DiscountType.AssignedToCategories, cumulative: true, percent: 10);
        a.AppliedToSubCategories = true;
        a.Categories.Add(new CartRuleCategory { CategoryId = 1, Category = women });
        var b = Rule(2, "B silk", DiscountType.AssignedToBrands, cumulative: true, amount: 50);
        b.Brands.Add(new CartRuleBrand { BrandId = 5, Brand = brand });
        var c = Rule(3, "C coupon", DiscountType.AssignedToProducts, cumulative: true, percent: 20);
        c.IsCouponRequired = true;
        c.Coupons.Add(new Coupon { Code = "SKIRT20", CartRuleId = 3 });
        c.Products.Add(new CartRuleProduct { ProductId = 10 });
        var d = Rule(4, "D later", DiscountType.AssignedToProducts, percent: 30);
        d.StartOn = Now.AddDays(1);
        d.Products.Add(new CartRuleProduct { ProductId = 10 });
        var e = Rule(5, "E used up", DiscountType.AssignedToCategories, percent: 5);
        e.DiscountLimitation = DiscountLimitation.NTimesOnly;
        e.LimitationTimes = 1;
        e.Categories.Add(new CartRuleCategory { CategoryId = 2, Category = skirts });
        var f = Rule(6, "F other brand", DiscountType.AssignedToBrands, amount: 10);
        f.Brands.Add(new CartRuleBrand { BrandId = 99 });
        var orderTotal = Rule(7, "Order total", DiscountType.AssignedToOrderTotal, percent: 50);

        return new ProductDiscountAdminService(
            Repo(a, b, c, d, e, f, orderTotal).Object,
            Repo(new CartRuleUsage { CartRuleId = 5, OrderId = 100, UserId = 1 }).Object,
            Repo(parent, small, large).Object,
            Repo(links).Object,
            Repo(women, skirts).Object,
            new ProductPricingService(Mock.Of<ICurrencyService>()));
    }

    [Fact]
    public async Task GetForProduct_ListsTheDiscountsWithTheirStatusAndWhatShoppersGet()
    {
        var info = await CreateService().GetForProduct(10);

        Assert.Equal((200m, 300m, 2), (info.MinPrice, info.MaxPrice, info.VariantCount));
        Assert.Equal(["A women", "B silk", "C coupon", "D later", "E used up"], info.Discounts.Select(x => x.Name));
        var byName = info.Discounts.ToDictionary(x => x.Name);
        Assert.Equal(ProductDiscountStatus.Active, byName["A women"].Status);
        Assert.Equal(("category", "Women", true), (byName["A women"].MatchedBy, byName["A women"].MatchedName, byName["A women"].ViaSubCategory));
        Assert.Equal(("brand", "Silk"), (byName["B silk"].MatchedBy, byName["B silk"].MatchedName));
        Assert.True(byName["C coupon"].IsConditional);
        Assert.Equal("SKIRT20", byName["C coupon"].CouponCode);
        Assert.False(byName["C coupon"].IsApplied);
        Assert.Equal(ProductDiscountStatus.Scheduled, byName["D later"].Status);
        Assert.Equal(ProductDiscountStatus.UsedUp, byName["E used up"].Status);
        Assert.Equal((20m, 30m), (byName["A women"].AmountAtMinPrice, byName["A women"].AmountAtMaxPrice));

        // The cumulative automatic discounts add up (A + B); the coupon one is not counted.
        Assert.True(byName["A women"].IsApplied && byName["B silk"].IsApplied);
        Assert.Equal((70m, 80m), (info.AutomaticAtMinPrice, info.AutomaticAtMaxPrice));
    }

    [Fact]
    public async Task GetForProduct_AVariantMatchesThroughItsParent()
    {
        var info = await CreateService().GetForProduct(11);

        Assert.Equal((200m, 200m, 0), (info.MinPrice, info.MaxPrice, info.VariantCount));
        var coupon = Assert.Single(info.Discounts, x => x.Name == "C coupon");
        Assert.Equal(("product", "Skirt"), (coupon.MatchedBy, coupon.MatchedName));
        Assert.Equal(70m, info.AutomaticAtMinPrice);
    }

    [Fact]
    public async Task GetSummaries_CountsTheDiscountsOfEachProduct()
    {
        var summaries = (await CreateService().GetSummaries([10, 999])).ToList();

        var summary = Assert.Single(summaries);
        Assert.Equal((10, 3, 1, 1), (summary.ProductId, summary.ActiveCount, summary.ConditionalCount, summary.ScheduledCount));
        Assert.Equal(["A women", "B silk", "C coupon"], summary.ActiveNames);
    }

    private static ProductDiscountAdminService ServiceWith(params CartRule[] rules) => new(
        Repo(rules).Object,
        Repo<CartRuleUsage>().Object,
        Repo(WithId(new Product { Name = "Skirt", Price = 200 }, 10)).Object,
        Repo<ProductLink>().Object,
        Repo<Category>().Object,
        new ProductPricingService(Mock.Of<ICurrencyService>()));

    private static CartRule ProductRule(long id, string name, params long[] productIds)
    {
        var rule = Rule(id, name, DiscountType.AssignedToProducts, percent: 10);
        foreach (var productId in productIds)
        {
            rule.Products.Add(new CartRuleProduct { CartRuleId = id, ProductId = productId });
        }

        return rule;
    }

    [Fact]
    public async Task GetAssignable_ListsTheProductDiscountsAndWhichOnesHaveTheProduct()
    {
        var options = await CreateService().GetAssignable(10);

        Assert.Equal(["C coupon", "D later"], options.Select(x => x.Name));
        Assert.All(options, x => Assert.True(x.Assigned));
        Assert.Equal("SKIRT20", options[0].CouponCode);
        Assert.Null(await CreateService().GetAssignable(999));
    }

    [Fact]
    public async Task SetAssigned_AddsAndRemovesTheProduct()
    {
        var keep = ProductRule(1, "Keep", 10, 20);
        var add = ProductRule(2, "Add", 20);
        var drop = ProductRule(3, "Drop", 10, 30);

        var result = await ServiceWith(keep, add, drop).SetAssigned(10, [1, 2]);

        Assert.True(result.Success);
        Assert.Equal([10L, 20L], keep.Products.Select(x => x.ProductId).Order());
        Assert.Equal([10L, 20L], add.Products.Select(x => x.ProductId).Order());
        Assert.Equal([30L], drop.Products.Select(x => x.ProductId));
    }

    [Fact]
    public async Task SetAssigned_KeepsADiscountWithItsLastProduct()
    {
        var only = ProductRule(1, "Only", 10);

        var result = await ServiceWith(only).SetAssigned(10, []);

        Assert.False(result.Success);
        Assert.Single(only.Products);
    }

    [Fact]
    public async Task SetAssigned_RefusesOtherDiscountTypes()
    {
        var brand = Rule(4, "Brand", DiscountType.AssignedToBrands, amount: 10);

        var result = await ServiceWith(brand).SetAssigned(10, [4]);

        Assert.False(result.Success);
        Assert.Empty(brand.Products);
    }
}
