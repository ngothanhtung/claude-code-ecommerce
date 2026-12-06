using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using MockQueryable.Moq;
using Moq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;
using Xunit;

namespace VibeCommerce.Module.Orders.Tests;

public class AffiliateCommissionServiceTests
{
    private readonly List<AffiliateCommission> _commissions = [];
    private readonly List<AffiliatePayout> _payouts = [];
    private readonly List<Order> _orders = [];
    private readonly List<ReturnRequest> _returns = [];
    private readonly List<Affiliate> _affiliates = [];
    private readonly List<AffiliateCommissionRule> _rules = [];
    private readonly List<Product> _products = [];
    private readonly List<ProductLink> _productLinks = [];
    private readonly List<Category> _categories = [];
    private readonly List<Brand> _brands = [];
    private readonly Mock<IAffiliateTierService> _tiers = new();
    private readonly Dictionary<string, string> _settings = new() { ["Affiliates.HoldDays"] = "14", ["Affiliates.DefaultCommissionRate"] = "5" };
    private readonly Mock<IAffiliateEmailService> _emails = new();
    private long _nextId = 100;

    private static void SetId(EntityBaseWithTypedId<long> entity, long id) =>
        typeof(EntityBaseWithTypedId<long>).GetProperty(nameof(EntityBase.Id))!.SetValue(entity, id);

    private Mock<IRepository<T>> Repository<T>(List<T> list) where T : EntityBase
    {
        var repository = new Mock<IRepository<T>>();
        repository.Setup(r => r.Query()).Returns(() => list.ToList().BuildMock());
        repository.Setup(r => r.Add(It.IsAny<T>())).Callback<T>(x =>
        {
            if (x.Id == 0)
            {
                SetId(x, _nextId++);
            }

            list.Add(x);
        });
        repository.Setup(r => r.Remove(It.IsAny<T>())).Callback<T>(x => list.Remove(x));
        repository.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);
        repository.Setup(r => r.BeginTransaction()).Returns(new Mock<IDbContextTransaction>().Object);
        return repository;
    }

    private AffiliateCommissionService CreateService() => new(
        Repository(_commissions).Object,
        Repository(_payouts).Object,
        Repository(_orders).Object,
        Repository(_returns).Object,
        Repository(_affiliates).Object,
        new AffiliateRateResolver(Repository(_rules).Object, Repository(_products).Object, Repository(_productLinks).Object,
            Repository(_categories).Object, Repository(_brands).Object),
        _tiers.Object,
        _emails.Object,
        new ConfigurationBuilder().AddInMemoryCollection(_settings!).Build());

    private Affiliate AddAffiliate(long id, decimal? rate = null, long? userId = null)
    {
        var affiliate = new Affiliate
        {
            Status = AffiliateStatus.Active,
            CommissionRate = rate,
            UserId = userId,
            PayoutBankName = "VCB",
            PayoutAccountNumber = "0123456789",
            PayoutAccountHolder = "A"
        };
        SetId(affiliate, id);
        _affiliates.Add(affiliate);
        return affiliate;
    }

    private static OrderItem Item(long id, decimal price, int quantity, decimal discount = 0, bool giftCard = false, long productId = 0)
    {
        var item = new OrderItem { ProductId = productId, ProductPrice = price, Quantity = quantity, DiscountAmount = discount, Product = new Product { IsGiftCard = giftCard } };
        SetId(item, id);
        return item;
    }

    private Order AddOrder(long id, long customerId, long? affiliateId, params OrderItem[] items)
    {
        var order = new Order { CustomerId = customerId, AffiliateId = affiliateId, OrderStatus = OrderStatus.New, CreatedOn = DateTimeOffset.UtcNow };
        SetId(order, id);
        foreach (var item in items)
        {
            order.OrderItems.Add(item);
        }

        order.DiscountAmount = items.Sum(x => x.DiscountAmount);
        _orders.Add(order);
        return order;
    }

    [Fact]
    public void CommissionBase_GoodsAfterDiscountsWithoutGiftCardsAndReturns()
    {
        var order = new Order();
        order.OrderItems.Add(Item(1, 100000, 2, discount: 20000));   // 180 000
        order.OrderItems.Add(Item(2, 50000, 4));                     // 200 000
        order.OrderItems.Add(Item(3, 500000, 1, giftCard: true));    // never counts
        order.DiscountAmount = 20000;

        Assert.Equal(380000, AffiliateCommissionService.CommissionBase(order, null));
        // Half of line 2 returned.
        Assert.Equal(280000, AffiliateCommissionService.CommissionBase(order, new Dictionary<long, int> { [2] = 2 }));

        // An order-level discount of 88 000 (10% of every line) is spread over the lines.
        order.DiscountAmount = 20000 + 88000;
        Assert.Equal(342000, AffiliateCommissionService.CommissionBase(order, null));
    }

    [Fact]
    public void CommissionAmount_RoundsToTheCurrency() =>
        Assert.Equal(12346, AffiliateCommissionService.CommissionAmount(246913, 5, 0));

    [Fact]
    public async Task Commission_FollowsTheOrder()
    {
        AddAffiliate(1, rate: 10);
        var order = AddOrder(10, customerId: 7, affiliateId: 1, Item(1, 100000, 3));
        var service = CreateService();

        await service.SyncOrder(10, orderPlaced: true);
        var commission = Assert.Single(_commissions);
        Assert.Equal(AffiliateCommissionStatus.Pending, commission.Status);
        Assert.Equal(300000, commission.BaseAmount);
        Assert.Equal(30000, commission.Amount);

        // Completed: approved after the hold period.
        order.OrderStatus = OrderStatus.Complete;
        await service.SyncOrder(10);
        Assert.Equal(AffiliateCommissionStatus.Pending, commission.Status);
        Assert.NotNull(commission.EligibleOn);
        commission.EligibleOn = DateTimeOffset.UtcNow.AddMinutes(-1);
        commission.Order = order;
        await service.ApproveDue();
        Assert.Equal(AffiliateCommissionStatus.Approved, commission.Status);

        // One unit returned: the commission shrinks.
        _returns.Add(new ReturnRequest { OrderId = 10, OrderItemId = 1, Quantity = 1, Status = ReturnRequestStatus.Received });
        await service.SyncOrder(10);
        Assert.Equal(20000, commission.Amount);

        // Refunded: canceled; going on again reopens it.
        order.OrderStatus = OrderStatus.Refunded;
        await service.SyncOrder(10);
        Assert.Equal(AffiliateCommissionStatus.Canceled, commission.Status);
        order.OrderStatus = OrderStatus.Shipped;
        await service.SyncOrder(10);
        Assert.Equal(AffiliateCommissionStatus.Pending, commission.Status);
        Assert.Null(commission.EligibleOn);
    }

    [Fact]
    public async Task Commission_RejectedByTheStoreIsNotReopened()
    {
        AddAffiliate(1);
        AddOrder(10, 7, 1, Item(1, 100000, 1));
        var service = CreateService();
        await service.SyncOrder(10, orderPlaced: true);
        var commission = Assert.Single(_commissions);

        Assert.False((await service.Reject(commission.Id, "")).Success);
        Assert.True((await service.Reject(commission.Id, "Đơn ảo")).Success);
        await service.SyncOrder(10);
        Assert.Equal(AffiliateCommissionStatus.Canceled, commission.Status);
        Assert.True(commission.IsRejectedByStore);
    }

    [Fact]
    public async Task NoCommission_ForTheAffiliatesOwnOrdersOrLaterOrdersWhenFirstOrderOnly()
    {
        AddAffiliate(1, userId: 7);
        AddAffiliate(2);
        AddOrder(10, customerId: 7, affiliateId: 1, Item(1, 100000, 1));
        _settings["Affiliates.FirstOrderOnly"] = "true";
        var earlier = AddOrder(11, customerId: 8, affiliateId: 2, Item(2, 100000, 1));
        earlier.CreatedOn = DateTimeOffset.UtcNow.AddDays(-1);
        AddOrder(12, customerId: 8, affiliateId: 2, Item(3, 100000, 1));
        var service = CreateService();

        await service.SyncOrder(10, orderPlaced: true);
        await service.SyncOrder(12, orderPlaced: true);

        Assert.Empty(_commissions);
    }

    [Fact]
    public async Task Payout_GathersApprovedCommissionsAndRespectsTheMinimum()
    {
        AddAffiliate(1);
        _settings["Affiliates.MinimumPayout"] = "100000";
        var order = AddOrder(10, 7, 1, Item(1, 1000000, 1));
        var commission = new AffiliateCommission { AffiliateId = 1, OrderId = 10, Order = order, Amount = 50000, Status = AffiliateCommissionStatus.Approved };
        SetId(commission, 1);
        _commissions.Add(commission);
        var service = CreateService();

        Assert.Equal(AffiliateErrors.PayoutBelowMinimum, (await service.CreatePayout(1, byStore: false)).Error);

        var created = await service.CreatePayout(1, byStore: true);
        Assert.True(created.Success);
        var payout = Assert.Single(_payouts);
        Assert.Equal(50000, payout.Amount);
        Assert.Equal(payout.Id, commission.PayoutId);
        Assert.Equal(AffiliateErrors.PayoutOpen, (await service.CreatePayout(1, byStore: true)).Error);

        payout.Commissions.Add(commission);
        Assert.True((await service.MarkPayoutPaid(payout.Id, "FT123", null)).Success);
        Assert.Equal(AffiliatePayoutStatus.Paid, payout.Status);
        Assert.Equal(AffiliateCommissionStatus.Paid, commission.Status);
        _emails.Verify(x => x.PayoutPaid(payout), Times.Once);
    }

    [Fact]
    public async Task RejectedPayout_ReleasesItsCommissions()
    {
        AddAffiliate(1);
        var commission = new AffiliateCommission { AffiliateId = 1, OrderId = 10, Amount = 50000, Status = AffiliateCommissionStatus.Approved, PayoutId = 5 };
        var payout = new AffiliatePayout { AffiliateId = 1, Amount = 50000 };
        SetId(payout, 5);
        payout.Commissions.Add(commission);
        _payouts.Add(payout);
        _commissions.Add(commission);
        var service = CreateService();

        Assert.False((await service.RejectPayout(5, " ")).Success);
        Assert.True((await service.RejectPayout(5, "Sai số tài khoản")).Success);
        Assert.Equal(AffiliatePayoutStatus.Rejected, payout.Status);
        Assert.Null(commission.PayoutId);
        Assert.Equal(AffiliateCommissionStatus.Approved, commission.Status);
    }

    private Product AddProduct(long id, string name, long? brandId = null, params long[] categoryIds)
    {
        var product = new Product { Name = name, BrandId = brandId };
        SetId(product, id);
        foreach (var categoryId in categoryIds)
        {
            product.AddCategory(new ProductCategory { CategoryId = categoryId });
        }

        _products.Add(product);
        return product;
    }

    private void AddCategory(long id, string name, long? parentId = null)
    {
        var category = new Category { Name = name, ParentId = parentId };
        SetId(category, id);
        _categories.Add(category);
    }

    private void AddRule(AffiliateCommissionTarget type, long targetId, decimal rate)
    {
        var rule = new AffiliateCommissionRule { TargetType = type, TargetId = targetId, Rate = rate };
        SetId(rule, _nextId++);
        _rules.Add(rule);
    }

    [Fact]
    public async Task Commission_UsesProductThenNearestCategoryThenBrandRules()
    {
        AddCategory(1, "Điện tử");
        AddCategory(2, "Điện thoại", parentId: 1);
        var brand = new Brand { Name = "Táo" };
        SetId(brand, 9);
        _brands.Add(brand);
        AddProduct(100, "Điện thoại A", null, 2);          // category "Điện thoại" (child): 3%
        AddProduct(101, "Tai nghe", null, 1);              // category "Điện tử": 2%
        AddProduct(102, "Ốp lưng", brandId: 9);            // brand: 8%
        AddProduct(103, "Sạc nhanh", null, 2);             // product rule wins: 0%
        AddProduct(104, "Áo thun");                        // no rule: tier / own / default
        AddRule(AffiliateCommissionTarget.Category, 1, 2);
        AddRule(AffiliateCommissionTarget.Category, 2, 3);
        AddRule(AffiliateCommissionTarget.Brand, 9, 8);
        AddRule(AffiliateCommissionTarget.Product, 103, 0);
        var affiliate = AddAffiliate(1);
        affiliate.Tier = new AffiliateTier { Name = "Vàng", Rate = 7 };
        AddOrder(10, 7, 1,
            Item(1, 1000000, 1, productId: 100),
            Item(2, 100000, 1, productId: 101),
            Item(3, 100000, 1, productId: 102),
            Item(4, 100000, 1, productId: 103),
            Item(5, 100000, 1, productId: 104));
        var service = CreateService();

        await service.SyncOrder(10, orderPlaced: true);

        var commission = Assert.Single(_commissions);
        Assert.Equal(1400000, commission.BaseAmount);
        // 30 000 + 2 000 + 8 000 + 0 + 7 000
        Assert.Equal(47000, commission.Amount);
        Assert.Equal(3.36m, commission.Rate);
        var lines = commission.Items.ToDictionary(x => x.ProductId);
        Assert.Equal((AffiliateRateSource.Category, "Điện thoại", 3m), (lines[100].RateSource, lines[100].RateSourceName, lines[100].Rate));
        Assert.Equal((AffiliateRateSource.Category, "Điện tử"), (lines[101].RateSource, lines[101].RateSourceName));
        Assert.Equal((AffiliateRateSource.Brand, "Táo"), (lines[102].RateSource, lines[102].RateSourceName));
        Assert.Equal((AffiliateRateSource.Product, 0m), (lines[103].RateSource, lines[103].Rate));
        Assert.Equal((AffiliateRateSource.Tier, "Vàng", 7m), (lines[104].RateSource, lines[104].RateSourceName, lines[104].Rate));
    }

    [Fact]
    public async Task Commission_RatesStayFixedWhenRulesChange()
    {
        AddProduct(100, "Áo");
        AddAffiliate(1, rate: 10);
        AddOrder(10, 7, 1, Item(1, 100000, 2, productId: 100));
        var service = CreateService();
        await service.SyncOrder(10, orderPlaced: true);
        var commission = Assert.Single(_commissions);
        Assert.Equal(20000, commission.Amount);

        // A rule added later does not change the order already placed; a return only shrinks the base.
        AddRule(AffiliateCommissionTarget.Product, 100, 50);
        _returns.Add(new ReturnRequest { OrderId = 10, OrderItemId = 1, Quantity = 1, Status = ReturnRequestStatus.Received });
        await service.SyncOrder(10);
        Assert.Equal(10000, commission.Amount);
        Assert.Equal(10, Assert.Single(commission.Items).Rate);
    }

    [Fact]
    public async Task PaidCommission_ChangesBecomeAnAdjustmentForTheNextPayout()
    {
        AddProduct(100, "Áo");
        AddAffiliate(1, rate: 10);
        var order = AddOrder(10, 7, 1, Item(1, 100000, 2, productId: 100));
        var service = CreateService();
        await service.SyncOrder(10, orderPlaced: true);
        var commission = Assert.Single(_commissions);
        commission.Order = order;
        commission.Status = AffiliateCommissionStatus.Paid;

        // One unit returned after the payout: 10 000 taken back.
        _returns.Add(new ReturnRequest { OrderId = 10, OrderItemId = 1, Quantity = 1, Status = ReturnRequestStatus.Received });
        await service.SyncOrder(10);
        Assert.Equal(20000, commission.Amount);
        var adjustment = Assert.Single(_commissions, x => x.Kind == AffiliateCommissionKind.Adjustment);
        Assert.Equal(-10000, adjustment.Amount);
        Assert.Equal(-100000, adjustment.BaseAmount);
        Assert.Equal(AffiliateCommissionStatus.Approved, adjustment.Status);

        // Refunded: the whole commission is taken back (the open adjustment grows, no second one).
        order.OrderStatus = OrderStatus.Refunded;
        await service.SyncOrder(10);
        Assert.Equal(-20000, Assert.Single(_commissions, x => x.Kind == AffiliateCommissionKind.Adjustment).Amount);

        // Going on again: nothing left to adjust.
        order.OrderStatus = OrderStatus.Shipped;
        _returns.Clear();
        await service.SyncOrder(10);
        Assert.DoesNotContain(_commissions, x => x.Kind == AffiliateCommissionKind.Adjustment);
    }

    [Fact]
    public async Task PaidCommission_NoAdjustmentWhenClawbackIsOffOrWaived()
    {
        AddProduct(100, "Áo");
        AddAffiliate(1, rate: 10);
        var order = AddOrder(10, 7, 1, Item(1, 100000, 1, productId: 100));
        var service = CreateService();
        await service.SyncOrder(10, orderPlaced: true);
        var commission = Assert.Single(_commissions);
        commission.Status = AffiliateCommissionStatus.Paid;
        order.OrderStatus = OrderStatus.Canceled;

        _settings["Affiliates.ClawbackAfterPayout"] = "false";
        await CreateService().SyncOrder(10);
        Assert.Single(_commissions);

        _settings["Affiliates.ClawbackAfterPayout"] = "true";
        await service.SyncOrder(10);
        var adjustment = Assert.Single(_commissions, x => x.Kind == AffiliateCommissionKind.Adjustment);
        Assert.True((await service.Reject(adjustment.Id, "Bỏ qua lần này")).Success);
        await service.SyncOrder(10);
        Assert.Equal(AffiliateCommissionStatus.Canceled, Assert.Single(_commissions, x => x.Kind == AffiliateCommissionKind.Adjustment).Status);
        Assert.False((await service.Adjust(adjustment.Id, 1000, "x")).Success);
    }

    [Fact]
    public async Task Payout_NetsClawbacksAgainstNewCommissions()
    {
        AddAffiliate(1);
        _settings["Affiliates.MinimumPayout"] = "0";
        _commissions.Add(new AffiliateCommission { AffiliateId = 1, OrderId = 10, Amount = 50000, Status = AffiliateCommissionStatus.Approved });
        _commissions.Add(new AffiliateCommission { AffiliateId = 1, OrderId = 9, Kind = AffiliateCommissionKind.Adjustment, Amount = -20000, Status = AffiliateCommissionStatus.Approved });
        var service = CreateService();

        Assert.True((await service.CreatePayout(1, byStore: false)).Success);
        Assert.Equal(30000, Assert.Single(_payouts).Amount);

        // Only a clawback left: nothing to pay.
        _payouts.Clear();
        _commissions.RemoveAt(0);
        _commissions[0].PayoutId = null;
        Assert.Equal(AffiliateErrors.NothingToPay, (await service.CreatePayout(1, byStore: true)).Error);
    }

    [Fact]
    public void TierFor_PicksTheHighestTierReached()
    {
        var tiers = new[]
        {
            new AffiliateTier { Name = "Đồng", MinSales = 0, Rate = 5 },
            new AffiliateTier { Name = "Bạc", MinSales = 10000000, Rate = 6 },
            new AffiliateTier { Name = "Vàng", MinSales = 50000000, Rate = 8 }
        };
        Assert.Equal("Đồng", AffiliateTierService.TierFor(tiers, 0)!.Name);
        Assert.Equal("Bạc", AffiliateTierService.TierFor(tiers, 10000000)!.Name);
        Assert.Equal("Vàng", AffiliateTierService.TierFor(tiers, 99000000)!.Name);
        Assert.Null(AffiliateTierService.TierFor(tiers.Skip(1), 5000));
    }

    [Fact]
    public async Task TierService_MovesUpWithApprovedSalesAndEmails()
    {
        var tierList = new List<AffiliateTier>();
        foreach (var (name, min, rate, id) in new[] { ("Đồng", 0m, 5m, 1L), ("Bạc", 1000000m, 6m, 2L) })
        {
            var tier = new AffiliateTier { Name = name, MinSales = min, Rate = rate };
            SetId(tier, id);
            tierList.Add(tier);
        }

        var affiliate = AddAffiliate(1);
        var order = AddOrder(10, 7, 1, Item(1, 1, 1));
        _commissions.Add(new AffiliateCommission { AffiliateId = 1, OrderId = 10, Order = order, BaseAmount = 600000, Status = AffiliateCommissionStatus.Approved });
        _commissions.Add(new AffiliateCommission { AffiliateId = 1, OrderId = 11, Order = order, BaseAmount = 900000, Status = AffiliateCommissionStatus.Pending });
        var tiers = new AffiliateTierService(Repository(tierList).Object, Repository(_affiliates).Object, Repository(_commissions).Object, _emails.Object,
            new ConfigurationBuilder().AddInMemoryCollection(_settings!).Build());

        Assert.True(await tiers.Refresh(1));
        Assert.Equal(1, affiliate.TierId);

        // The pending commission is approved: up to Silver, with an email.
        _commissions[1].Status = AffiliateCommissionStatus.Approved;
        Assert.True(await tiers.Refresh(1));
        Assert.Equal(2, affiliate.TierId);
        _emails.Verify(x => x.TierUpgraded(1, tierList[1]), Times.Once);

        // A locked tier never moves.
        affiliate.IsTierLocked = true;
        _commissions.Clear();
        Assert.False(await tiers.Refresh(1));
        Assert.Equal(2, affiliate.TierId);
    }

    [Theory]
    [InlineData("Nguyễn Văn An", "N*** V*** A***")]
    [InlineData("  minh   anh ", "M*** A***")]
    [InlineData("", "***")]
    public void MaskName_HidesTheCustomer(string name, string expected) => Assert.Equal(expected, AffiliateProgramService.MaskName(name));

    [Fact]
    public void MaskAccount_KeepsTheLastFourDigits() => Assert.Equal("•••• 6789", AffiliateProgramService.MaskAccount("0123456789"));
}
