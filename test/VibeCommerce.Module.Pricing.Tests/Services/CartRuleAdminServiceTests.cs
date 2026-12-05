using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MockQueryable.Moq;
using Moq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Pricing.BackOffice.Services;
using VibeCommerce.Module.Pricing.BackOffice.ViewModels;
using VibeCommerce.Module.Pricing.Models;
using Xunit;

namespace VibeCommerce.Module.Pricing.Tests.Services;

public class CartRuleAdminServiceTests
{
    private static Mock<IRepository<T>> Repo<T>(params T[] items) where T : class, IEntityWithTypedId<long>
    {
        var repo = new Mock<IRepository<T>>();
        repo.Setup(r => r.Query()).Returns(new List<T>(items).BuildMock());
        return repo;
    }

    [Fact]
    public void GetGrid_ReturnsThePagedRules()
    {
        var rule = new CartRule { Name = "Rule A", IsActive = true, DiscountType = DiscountType.AssignedToShipping, UsePercentage = true, DiscountPercentage = 100 };
        var service = new CartRuleAdminService(Repo(rule).Object, Repo<CartRuleUsage>().Object, Repo<Coupon>().Object, Mock.Of<IRepository<Product>>(), Mock.Of<IRepository<ProductLink>>(), Mock.Of<IProductPricingService>(), Mock.Of<IMediaService>());

        var result = service.GetGrid(new SmartTableParam
        {
            Pagination = new Pagination { Start = 0, Number = 10 },
            Search = new Search(),
            Sort = new Sort()
        });

        Assert.Equal(1, result.TotalRecord);
        var item = Assert.Single(result.Items);
        Assert.Equal("Rule A", item.Name);
        Assert.Equal(DiscountType.AssignedToShipping, item.DiscountType);
        Assert.Null(item.CouponCode);
    }

    [Fact]
    public async Task Create_AddsTheDiscountWithItsCouponAndTargets()
    {
        var cartRules = Repo<CartRule>();
        CartRule added = null;
        cartRules.Setup(r => r.Add(It.IsAny<CartRule>())).Callback<CartRule>(x => added = x);
        var service = new CartRuleAdminService(cartRules.Object, Repo<CartRuleUsage>().Object, Repo<Coupon>().Object, Mock.Of<IRepository<Product>>(), Mock.Of<IRepository<ProductLink>>(), Mock.Of<IProductPricingService>(), Mock.Of<IMediaService>());

        var result = await service.Create(new CartRuleForm
        {
            Name = "Test discount",
            IsActive = true,
            StartOn = DateTimeOffset.UtcNow,
            EndOn = DateTimeOffset.UtcNow.AddDays(7),
            IsCouponRequired = true,
            CouponCode = " SALE10 ",
            DiscountType = DiscountType.AssignedToCategories,
            UsePercentage = true,
            DiscountPercentage = 10,
            MaxDiscountAmount = 50,
            MaxDiscountedQuantity = 2,
            DiscountLimitation = DiscountLimitation.NTimesPerCustomer,
            LimitationTimes = 1,
            Categories = [new CartRuleItemVm { Id = 3 }],
            Brands = [new CartRuleItemVm { Id = 9 }], // not a brand discount: dropped
            CustomerGroupIds = [4]
        });

        Assert.True(result.Success);
        cartRules.Verify(r => r.SaveChangesAsync(), Times.Once);
        Assert.Equal("SALE10", Assert.Single(added.Coupons).Code);
        Assert.Equal(3, Assert.Single(added.Categories).CategoryId);
        Assert.Empty(added.Brands);
        Assert.Equal(4, Assert.Single(added.CustomerGroups).CustomerGroupId);
        Assert.Equal(0, added.DiscountAmount);
        Assert.Equal(2, added.MaxDiscountedQuantity);
    }

    [Fact]
    public async Task Create_RefusesACouponCodeUsedByAnotherDiscount()
    {
        var other = new Coupon { Code = "SALE10", CartRuleId = 7 };
        var cartRules = Repo<CartRule>();
        var service = new CartRuleAdminService(cartRules.Object, Repo<CartRuleUsage>().Object, Repo(other).Object, Mock.Of<IRepository<Product>>(), Mock.Of<IRepository<ProductLink>>(), Mock.Of<IProductPricingService>(), Mock.Of<IMediaService>());

        var result = await service.Create(new CartRuleForm { Name = "Dup", IsCouponRequired = true, CouponCode = "sale10", DiscountAmount = 5 });

        Assert.False(result.Success);
        cartRules.Verify(r => r.Add(It.IsAny<CartRule>()), Times.Never);
    }

    [Fact]
    public async Task Create_NeedsTargetsForProductLevelTypes()
    {
        var service = new CartRuleAdminService(Repo<CartRule>().Object, Repo<CartRuleUsage>().Object, Repo<Coupon>().Object, Mock.Of<IRepository<Product>>(), Mock.Of<IRepository<ProductLink>>(), Mock.Of<IProductPricingService>(), Mock.Of<IMediaService>());

        var result = await service.Create(new CartRuleForm { Name = "Brands", DiscountType = DiscountType.AssignedToBrands, DiscountAmount = 5 });

        Assert.False(result.Success);
    }

    private static T WithId<T>(T entity, long id) where T : EntityBaseWithTypedId<long>
    {
        typeof(EntityBaseWithTypedId<long>).GetProperty(nameof(EntityBaseWithTypedId<long>.Id))!.SetValue(entity, id);
        return entity;
    }

    [Fact]
    public async Task GetProductPrices_UsesTheSellingPriceAndTheVariantsRange()
    {
        var now = DateTimeOffset.UtcNow;
        var onSale = WithId(new Product { Name = "Scarf", Price = 100, SpecialPrice = 80, SpecialPriceStart = now.AddDays(-1), SpecialPriceEnd = now.AddDays(1) }, 1);
        var expired = WithId(new Product { Name = "Hat", Price = 60, SpecialPrice = 40, SpecialPriceStart = now.AddDays(-9), SpecialPriceEnd = now.AddDays(-1) }, 2);
        var shirt = WithId(new Product { Name = "Shirt", Price = 200 }, 3);
        var small = WithId(new Product { Name = "Shirt S", Price = 200 }, 4);
        var large = WithId(new Product { Name = "Shirt L", Price = 250 }, 5);
        var gone = WithId(new Product { Name = "Shirt XL", Price = 10, IsDeleted = true }, 6);
        var links = new[] { small, large, gone }.Select(v => new ProductLink { ProductId = 3, Product = shirt, LinkedProductId = v.Id, LinkedProduct = v, LinkType = ProductLinkType.Super }).ToArray();
        var service = new CartRuleAdminService(
            Repo<CartRule>().Object, Repo<CartRuleUsage>().Object, Repo<Coupon>().Object,
            Repo(onSale, expired, shirt, small, large, gone).Object, Repo(links).Object,
            new ProductPricingService(Mock.Of<ICurrencyService>()), Mock.Of<IMediaService>());

        var prices = (await service.GetProductPrices([1, 2, 3, 99])).ToDictionary(x => x.Id);

        Assert.Equal(3, prices.Count);
        Assert.Equal(new CartRuleProductPrice(1, 80, 80, 0, true), prices[1]);
        Assert.Equal(new CartRuleProductPrice(2, 60, 60, 0, false), prices[2]);
        Assert.Equal(new CartRuleProductPrice(3, 200, 250, 2, false), prices[3]);
    }
}
