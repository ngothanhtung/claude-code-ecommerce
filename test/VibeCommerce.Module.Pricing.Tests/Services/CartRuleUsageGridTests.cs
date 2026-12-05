using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Moq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Pricing.BackOffice.Services;
using VibeCommerce.Module.Pricing.Models;
using Xunit;

namespace VibeCommerce.Module.Pricing.Tests.Services;

public class CartRuleUsageGridTests
{
    [Fact]
    public void GetUsageGrid_ReturnsAResult()
    {
        // Arrange
        var cartRuleUsageRepositoryMock = new Mock<IRepository<CartRuleUsage>>();
        var service = new CartRuleAdminService(Mock.Of<IRepository<CartRule>>(), cartRuleUsageRepositoryMock.Object, Mock.Of<IRepository<Coupon>>(), Mock.Of<IRepository<Product>>(), Mock.Of<IRepository<ProductLink>>(), Mock.Of<IProductPricingService>(), Mock.Of<IMediaService>());
        var smartTableParam = new SmartTableParam() { Pagination = new Pagination() { }, Search = new Search() { }, Sort = new Sort() };

        // Act
        var result = service.GetUsageGrid(smartTableParam);

        // Assert
        Assert.NotNull(result);
    }

    [Fact]
    public void GetUsageGrid_ReturnsTheFilteredUsages()
    {
        // Arrange
        var cartRuleUsageRepositoryMock = new Mock<IRepository<CartRuleUsage>>();
        var service = new CartRuleAdminService(Mock.Of<IRepository<CartRule>>(), cartRuleUsageRepositoryMock.Object, Mock.Of<IRepository<Coupon>>(), Mock.Of<IRepository<Product>>(), Mock.Of<IRepository<ProductLink>>(), Mock.Of<IProductPricingService>(), Mock.Of<IMediaService>());

        var smartTableParam = new SmartTableParam()
        {
            Pagination = new Pagination() { },
            Search = new Search
            {

                PredicateObject = []
            },
            Sort = new Sort() { }
        };
        smartTableParam.Search.PredicateObject.Add("RuleName", "TestRule");
        smartTableParam.Search.PredicateObject.Add("CouponCode", "TestCoupon");
        smartTableParam.Search.PredicateObject.Add("FullName", "TestUser");
        smartTableParam.Search.PredicateObject.Add("CreatedOn", new JsonObject
        {
            { "after" , DateTimeOffset.Now.AddDays(-7)},
            { "before" , DateTimeOffset.Now}
        });

        // Mocking the IQueryable<CartRuleUsage>
        var cartRuleUsageData = new List<CartRuleUsage>
        {
            new() {
                CartRuleId = 101,
                CartRule = new CartRule { Name = "TestRule" },
                UserId = 201,
                User = new User { FullName = "TestUser" },
                Coupon = new Coupon { Code = "TestCoupon" },
                OrderId = 301,
                CreatedOn = DateTimeOffset.Now.AddDays(-5)
            },
            // Add more data as needed for testing different scenarios
        }.AsQueryable();

        cartRuleUsageRepositoryMock.Setup(r => r.Query()).Returns(cartRuleUsageData);

        // Act
        var result = service.GetUsageGrid(smartTableParam);

        // Assert
        var jsonResult = new { Value = result };
        //var cartRuleUsages = Assert.IsType<SmartTableResult<searchobject>>(jsonResult.Value);

        // Add more assertions based on your expectations for the result
        Assert.NotNull(jsonResult.Value);
        var serializeobj = JsonSerializer.Serialize(jsonResult.Value, VibeJson.Web);
        var deserializeobj = JsonSerializer.Deserialize<searchObject>(serializeobj, VibeJson.Web);
        Assert.Equal("TestRule", deserializeobj.Items[0].CartRuleName);
        Assert.Equal("TestUser", deserializeobj.Items[0].FullName);
        Assert.Equal("TestCoupon", deserializeobj.Items[0].CouponCode);
        Assert.Equal(101, deserializeobj.Items[0].CartRuleId);
        Assert.Equal(201, deserializeobj.Items[0].UserId);
        Assert.Equal(301, deserializeobj.Items[0].OrderId);

    }

    public class Itemsobject
    {
        public long Id { get; set; }
        public long CartRuleId { get; set; }
        public string CartRuleName { get; set; }
        public long UserId { get; set; }
        public string FullName { get; set; }
        public string CouponCode { get; set; }
        public long OrderId { get; set; }
        public DateTimeOffset CreatedOn { get; set; }
    }

    public class searchObject
    {
        public List<Itemsobject> Items { get; set; }

        public int NumberOfPages { get; set; }

        public int TotalRecord { get; set; }
    }
}

