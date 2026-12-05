using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MockQueryable.Moq;
using Moq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Infrastructure.Web.SmartTable;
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
        var service = new CartRuleAdminService(Repo(rule).Object, Repo<CartRuleUsage>().Object, Repo<Coupon>().Object);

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
        var service = new CartRuleAdminService(cartRules.Object, Repo<CartRuleUsage>().Object, Repo<Coupon>().Object);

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
        var service = new CartRuleAdminService(cartRules.Object, Repo<CartRuleUsage>().Object, Repo(other).Object);

        var result = await service.Create(new CartRuleForm { Name = "Dup", IsCouponRequired = true, CouponCode = "sale10", DiscountAmount = 5 });

        Assert.False(result.Success);
        cartRules.Verify(r => r.Add(It.IsAny<CartRule>()), Times.Never);
    }

    [Fact]
    public async Task Create_NeedsTargetsForProductLevelTypes()
    {
        var service = new CartRuleAdminService(Repo<CartRule>().Object, Repo<CartRuleUsage>().Object, Repo<Coupon>().Object);

        var result = await service.Create(new CartRuleForm { Name = "Brands", DiscountType = DiscountType.AssignedToBrands, DiscountAmount = 5 });

        Assert.False(result.Success);
    }
}
