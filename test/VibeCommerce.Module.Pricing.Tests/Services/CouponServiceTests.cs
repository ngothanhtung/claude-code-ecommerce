using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using MockQueryable.Moq;
using Moq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Pricing.Models;
using VibeCommerce.Module.Pricing.Services;
using Xunit;

namespace VibeCommerce.Module.Pricing.Tests.Services;

public class CouponServiceTests
{
    private const long CustomerId = 1;

    private readonly List<CartRule> _rules = [];
    private readonly List<Coupon> _coupons = [];
    private readonly List<CartRuleUsage> _usages = [];
    private readonly List<Product> _products = [];
    private readonly List<ProductLink> _links = [];
    private readonly List<Category> _categories = [];
    private readonly User _customer = new() { Id = CustomerId };

    private static T WithId<T>(T entity, long id) where T : EntityBaseWithTypedId<long>
    {
        typeof(EntityBaseWithTypedId<long>).GetProperty(nameof(EntityBaseWithTypedId<long>.Id))!.SetValue(entity, id);
        return entity;
    }

    private Product AddProduct(long id, decimal price, long? brandId = null, params long[] categoryIds)
    {
        var product = WithId(new Product { Name = $"P{id}", Price = price, BrandId = brandId }, id);
        foreach (var categoryId in categoryIds)
        {
            product.AddCategory(new ProductCategory { CategoryId = categoryId, ProductId = id });
        }

        _products.Add(product);
        return product;
    }

    private CartRule AddRule(long id, DiscountType type, decimal? percent = null, decimal amount = 0, string coupon = null, Action<CartRule> configure = null)
    {
        var rule = WithId(new CartRule
        {
            Name = $"R{id}",
            IsActive = true,
            DiscountType = type,
            UsePercentage = percent.HasValue,
            DiscountPercentage = percent ?? 0,
            DiscountAmount = amount,
            IsCouponRequired = coupon != null
        }, id);
        if (coupon != null)
        {
            var c = WithId(new Coupon { Code = coupon, CartRuleId = id, CartRule = rule }, id * 100);
            rule.Coupons.Add(c);
            _coupons.Add(c);
        }

        configure?.Invoke(rule);
        _rules.Add(rule);
        return rule;
    }

    private static Mock<IRepository<T>> Repo<T>(List<T> items) where T : class, IEntityWithTypedId<long>
    {
        var repo = new Mock<IRepository<T>>();
        repo.Setup(r => r.Query()).Returns(() => items.BuildMock());
        return repo;
    }

    private CouponService Service()
    {
        var localizer = new Mock<IStringLocalizer>();
        localizer.Setup(x => x[It.IsAny<string>(), It.IsAny<object[]>()])
            .Returns((string name, object[] args) => new LocalizedString(name, string.Format(name, args)));
        var factory = new Mock<IStringLocalizerFactory>();
        factory.Setup(x => x.Create(It.IsAny<Type>())).Returns(localizer.Object);
        var currency = new Mock<ICurrencyService>();
        currency.Setup(x => x.FormatCurrency(It.IsAny<decimal>())).Returns((decimal v) => v.ToString("0"));

        return new CouponService(
            Repo(_coupons).Object, Repo(_rules).Object, Repo(_usages).Object, Repo(_products).Object, Repo(_links).Object,
            Repo(_categories).Object, Repo(new List<User> { _customer }).Object, factory.Object, currency.Object);
    }

    private static CartInfoForCoupon Cart(decimal? shipping, params (long ProductId, int Quantity)[] items) => new()
    {
        Items = [.. items.Select(x => new CartItemForCoupon { ProductId = x.ProductId, Quantity = x.Quantity })],
        ShippingAmount = shipping
    };

    [Fact]
    public async Task AutomaticOrderTotalDiscount_AppliesWithoutCoupon()
    {
        AddProduct(1, 100);
        AddRule(1, DiscountType.AssignedToOrderTotal, percent: 10, configure: r => r.MaxDiscountAmount = 25);

        var result = await Service().Validate(CustomerId, null, Cart(null, (1, 3)));

        Assert.True(result.Succeeded);
        Assert.Equal(25, result.OrderDiscountAmount); // 10% of 300 capped at 25
        Assert.Equal("R1", result.CouponRuleName);
        Assert.Null(result.CouponCode);
    }

    [Fact]
    public async Task CategoryDiscount_CoversVariantsAndSubcategories_UpToMaxQuantity()
    {
        _categories.Add(WithId(new Category { Name = "Root" }, 10));
        _categories.Add(WithId(new Category { Name = "Child", ParentId = 10 }, 11));
        AddProduct(1, 200, null, 11); // parent product in the subcategory
        AddProduct(2, 200); // its variant: no categories of its own
        _links.Add(new ProductLink { ProductId = 1, LinkedProductId = 2, LinkType = ProductLinkType.Super });
        AddRule(1, DiscountType.AssignedToCategories, amount: 50, configure: r =>
        {
            r.Categories.Add(new CartRuleCategory { CategoryId = 10 });
            r.AppliedToSubCategories = true;
            r.MaxDiscountedQuantity = 2;
        });

        var result = await Service().Validate(CustomerId, null, Cart(null, (2, 5)));

        Assert.Equal(100, result.ProductDiscountAmount); // 50 on 2 of the 5 units
        Assert.Equal(100, Assert.Single(result.DiscountedProducts).DiscountAmount);
    }

    [Fact]
    public async Task SameType_GivesTheBestOfSingleOrCumulative()
    {
        AddProduct(1, 100, brandId: 5);
        AddRule(1, DiscountType.AssignedToBrands, percent: 30, configure: r => r.Brands.Add(new CartRuleBrand { BrandId = 5 }));
        AddRule(2, DiscountType.AssignedToProducts, amount: 20, configure: r => { r.Products.Add(new CartRuleProduct { ProductId = 1 }); r.IsCumulative = true; });
        AddRule(3, DiscountType.AssignedToProducts, amount: 15, configure: r => { r.Products.Add(new CartRuleProduct { ProductId = 1 }); r.IsCumulative = true; });

        var result = await Service().Validate(CustomerId, null, Cart(null, (1, 1)));

        Assert.Equal(35, result.ProductDiscountAmount); // 20 + 15 cumulative beats the single 30
        Assert.Equal(["R2", "R3"], result.AppliedDiscounts.Select(x => x.Name).Order());
    }

    [Fact]
    public async Task DifferentTypes_AddUp_SubtotalOnGoods_TotalWithShipping()
    {
        AddProduct(1, 100);
        AddRule(1, DiscountType.AssignedToProducts, percent: 50, configure: r => r.Products.Add(new CartRuleProduct { ProductId = 1 }));
        AddRule(2, DiscountType.AssignedToOrderSubTotal, percent: 10);
        AddRule(3, DiscountType.AssignedToShipping, amount: 10);
        AddRule(4, DiscountType.AssignedToOrderTotal, percent: 10);

        var checkout = await Service().Validate(CustomerId, null, Cart(30, (1, 2)));
        var cart = await Service().Validate(CustomerId, null, Cart(null, (1, 2)));

        Assert.Equal(100, checkout.ProductDiscountAmount);
        Assert.Equal(10, checkout.SubTotalDiscountAmount); // 10% of 200 - 100
        Assert.Equal(10, checkout.ShippingDiscountAmount);
        Assert.Equal(11, checkout.OrderTotalDiscountAmount); // 10% of (90 goods + 20 shipping)
        Assert.Equal(121, checkout.DiscountAmount);
        Assert.Equal(9, cart.OrderTotalDiscountAmount); // shipping unknown: 10% of the 90 goods
    }

    [Fact]
    public async Task ShippingCoupon_IsAcceptedBeforeTheFeeIsKnown()
    {
        AddProduct(1, 100);
        AddRule(1, DiscountType.AssignedToShipping, amount: 20, coupon: "SHIP");

        var inCart = await Service().Validate(CustomerId, "ship", Cart(null, (1, 1)));
        var atCheckout = await Service().Validate(CustomerId, "ship", Cart(15, (1, 1)));

        Assert.True(inCart.Succeeded);
        Assert.Equal("SHIP", inCart.CouponCode);
        Assert.Equal(DiscountType.AssignedToShipping, inCart.CouponDiscountType);
        Assert.Equal(0, inCart.ShippingDiscountAmount);
        Assert.Equal(15, atCheckout.ShippingDiscountAmount); // capped at the fee
        Assert.Equal(100, Assert.Single(atCheckout.AppliedDiscounts).CouponId);
    }

    [Fact]
    public async Task UnknownCoupon_FailsButKeepsAutomaticDiscounts()
    {
        AddProduct(1, 100);
        AddRule(1, DiscountType.AssignedToOrderTotal, amount: 10);

        var result = await Service().Validate(CustomerId, "NOPE", Cart(null, (1, 1)));

        Assert.False(result.Succeeded);
        Assert.Equal("The coupon NOPE does not exist.", result.ErrorMessage);
        Assert.Equal(10, result.OrderDiscountAmount);
    }

    [Fact]
    public async Task CouponForOtherProducts_Fails()
    {
        AddProduct(1, 100);
        AddRule(1, DiscountType.AssignedToProducts, amount: 10, coupon: "P2", configure: r => r.Products.Add(new CartRuleProduct { ProductId = 2 }));

        var result = await Service().Validate(CustomerId, "P2", Cart(null, (1, 1)));

        Assert.False(result.Succeeded);
        Assert.False(result.CouponOutranked);
        Assert.Equal(0, result.DiscountAmount);
    }

    [Fact]
    public async Task CouponBeatenByABetterAutomaticDiscount_IsOutranked()
    {
        AddProduct(1, 100);
        AddRule(1, DiscountType.AssignedToOrderTotal, amount: 30);
        AddRule(2, DiscountType.AssignedToOrderTotal, amount: 10, coupon: "TEN");

        var result = await Service().Validate(CustomerId, "TEN", Cart(null, (1, 1)));

        Assert.False(result.Succeeded);
        Assert.True(result.CouponOutranked);
        Assert.Equal(30, result.OrderDiscountAmount);
        Assert.Null(result.CouponCode);
    }

    [Fact]
    public async Task Limitations_AndRequirements_AreChecked()
    {
        AddProduct(1, 100);
        AddRule(1, DiscountType.AssignedToOrderTotal, amount: 10, coupon: "ONCE", configure: r =>
        {
            r.DiscountLimitation = DiscountLimitation.NTimesPerCustomer;
            r.LimitationTimes = 1;
        });
        AddRule(2, DiscountType.AssignedToOrderTotal, amount: 50, configure: r => r.MinOrderSubTotal = 500);
        AddRule(3, DiscountType.AssignedToOrderTotal, amount: 40, configure: r => r.CustomerGroups.Add(new CartRuleCustomerGroup { CustomerGroupId = 9 }));
        _usages.Add(new CartRuleUsage { CartRuleId = 1, UserId = CustomerId, OrderId = 77 });

        var result = await Service().Validate(CustomerId, "ONCE", Cart(null, (1, 1)));

        Assert.False(result.Succeeded);
        Assert.Equal("You can use the discount R1 only 1 time(s).", result.ErrorMessage);
        Assert.Equal(0, result.DiscountAmount); // R2 needs 500, R3 another customer group

        _customer.CustomerGroups.Add(new CustomerGroupUser { UserId = CustomerId, CustomerGroupId = 9 });
        var member = await Service().Validate(CustomerId, null, Cart(null, (1, 1)));
        Assert.Equal(40, member.OrderDiscountAmount);
    }

    [Fact]
    public void AddCouponUsage_RecordsEachAppliedDiscount()
    {
        var usages = Repo(_usages);
        var added = new List<CartRuleUsage>();
        usages.Setup(x => x.Add(It.IsAny<CartRuleUsage>())).Callback<CartRuleUsage>(added.Add);
        var service = new CouponService(Repo(_coupons).Object, Repo(_rules).Object, usages.Object, Repo(_products).Object, Repo(_links).Object,
            Repo(_categories).Object, Repo(new List<User>()).Object, Mock.Of<IStringLocalizerFactory>(), Mock.Of<ICurrencyService>());

        service.AddCouponUsage(CustomerId, 5, new CouponValidationResult
        {
            AppliedDiscounts = [new AppliedDiscount(1, "A", DiscountType.AssignedToOrderTotal, null, 10), new AppliedDiscount(2, "B", DiscountType.AssignedToShipping, 200, 5)]
        });

        Assert.Equal(2, added.Count);
        Assert.All(added, x => Assert.Equal(5, x.OrderId));
        Assert.Equal(200, added[1].CouponId);
    }
}
