using System;
using System.Linq;
using System.Threading.Tasks;
using Moq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Pricing.BackOffice.Services;
using VibeCommerce.Module.Pricing.BackOffice.ViewModels;
using VibeCommerce.Module.Pricing.Models;
using Xunit;

namespace VibeCommerce.Module.Pricing.Tests.Services;

public class CartRuleAdminServiceTests
{
    [Fact]
    public void GetGrid_ReturnsThePagedRules()
    {
        var cartRules = new Mock<IRepository<CartRule>>();
        cartRules.Setup(r => r.Query()).Returns(new[] { new CartRule { Name = "Rule A", IsActive = true } }.AsQueryable());
        var service = new CartRuleAdminService(cartRules.Object, Mock.Of<IRepository<CartRuleUsage>>());

        var result = service.GetGrid(new SmartTableParam
        {
            Pagination = new Pagination { Start = 0, Number = 10 },
            Search = new Search(),
            Sort = new Sort()
        });

        Assert.Equal(1, result.TotalRecord);
        Assert.Equal("Rule A", Assert.Single(result.Items).Name);
    }

    [Fact]
    public async Task Create_AddsTheRuleWithItsCoupon()
    {
        var cartRules = new Mock<IRepository<CartRule>>();
        CartRule added = null;
        cartRules.Setup(r => r.Add(It.IsAny<CartRule>())).Callback<CartRule>(x => added = x);
        var service = new CartRuleAdminService(cartRules.Object, Mock.Of<IRepository<CartRuleUsage>>());

        await service.Create(new CartRuleForm
        {
            Name = "Test Cart Rule",
            IsActive = true,
            StartOn = DateTimeOffset.UtcNow,
            EndOn = DateTimeOffset.UtcNow.AddDays(7),
            IsCouponRequired = true,
            CouponCode = "SALE10",
            RuleToApply = "cart_fixed",
            DiscountAmount = 10,
            DiscountStep = 2,
            MaxDiscountAmount = 50,
            UsageLimitPerCoupon = 100,
            UsageLimitPerCustomer = 1
        });

        cartRules.Verify(r => r.SaveChangesAsync(), Times.Once);
        Assert.NotNull(added);
        Assert.Equal("Test Cart Rule", added.Name);
        Assert.Equal("SALE10", Assert.Single(added.Coupons).Code);
    }
}
