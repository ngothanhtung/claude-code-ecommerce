using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using MockQueryable.Moq;
using Moq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Pricing.Models;
using VibeCommerce.Module.Pricing.Services;
using Xunit;

namespace VibeCommerce.Module.Pricing.Tests.Services;

public class RewardPointsServiceTests
{
    private const long Customer = 7;
    private const long Guest = 8;

    private readonly List<RewardPointsHistory> _ledger = [];

    private RewardPointsService CreateService(Dictionary<string, string> settings = null)
    {
        var history = new Mock<IRepository<RewardPointsHistory>>();
        history.Setup(r => r.Query()).Returns(() => _ledger.ToList().BuildMock());
        history.Setup(r => r.Add(It.IsAny<RewardPointsHistory>())).Callback<RewardPointsHistory>(entry =>
        {
            typeof(EntityBaseWithTypedId<long>).GetProperty(nameof(EntityBase.Id))!.SetValue(entry, _ledger.Count + 1L);
            _ledger.Add(entry);
        });

        var customer = new User { Id = Customer, FullName = "Shopper" };
        customer.Roles.Add(new UserRole { UserId = Customer, RoleId = 2 });
        var guest = new User { Id = Guest, FullName = "Guest" };
        guest.Roles.Add(new UserRole { UserId = Guest, RoleId = 3 });
        var users = new Mock<IRepository<User>>();
        users.Setup(r => r.Query()).Returns(() => new List<User> { customer, guest }.BuildMock());

        var values = new Dictionary<string, string>
        {
            ["RewardPoints.Enabled"] = "true",
            ["RewardPoints.ExchangeRate"] = "1000",
            ["RewardPoints.PointsForPurchasesAmount"] = "100000",
            ["RewardPoints.PointsForPurchasesPoints"] = "10",
            ["RewardPoints.PurchasesPointsValidityDays"] = "45",
            ["RewardPoints.ActivationDelay"] = "0"
        };
        foreach (var (key, value) in settings ?? [])
        {
            values[key] = value;
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        return new RewardPointsService(history.Object, users.Object, configuration);
    }

    private RewardPointsHistory Entry(int points, DateTimeOffset? endOn = null, DateTimeOffset? activatedOn = null, long? orderId = null,
        RewardPointsType type = RewardPointsType.Admin)
    {
        var entry = new RewardPointsHistory
        {
            CustomerId = Customer,
            Points = points,
            RemainingPoints = points > 0 ? points : 0,
            Type = type,
            OrderId = orderId,
            EndOn = endOn,
            ActivatedOn = activatedOn ?? DateTimeOffset.UtcNow.AddDays(-1),
            CreatedOn = DateTimeOffset.UtcNow.AddDays(-1)
        };
        typeof(EntityBaseWithTypedId<long>).GetProperty(nameof(EntityBase.Id))!.SetValue(entry, _ledger.Count + 1L);
        _ledger.Add(entry);
        return entry;
    }

    [Fact]
    public void Redemption_AppliesTheMinimumThePercentAndThePerOrderLimit()
    {
        var settings = new RewardPointsSettings { Enabled = true, ExchangeRate = 1000 };
        Assert.Equal(new RewardPointsRedemption(150, 150000), settings.Redemption(150, 500000));
        // Never more than the total, whole points only.
        Assert.Equal(new RewardPointsRedemption(120, 120000), settings.Redemption(500, 120500));

        settings.MaximumRedeemedPercent = 50;
        Assert.Equal(100, settings.Redemption(500, 200000).Points);

        settings.MaximumPointsPerOrder = 30;
        Assert.Equal(30, settings.Redemption(500, 200000).Points);

        settings.MinimumPointsToUse = 600;
        Assert.Same(RewardPointsRedemption.None, settings.Redemption(500, 200000));

        settings.Enabled = false;
        settings.MinimumPointsToUse = 0;
        Assert.Same(RewardPointsRedemption.None, settings.Redemption(500, 200000));
    }

    [Fact]
    public void PointsForPurchase_CountsWholeStepsAboveTheMinimum()
    {
        var settings = new RewardPointsSettings { Enabled = true, PointsForPurchasesAmount = 100000, PointsForPurchasesPoints = 10, MinimumOrderTotal = 200000 };

        Assert.Equal(0, settings.PointsForPurchase(150000));
        Assert.Equal(20, settings.PointsForPurchase(299999));
        Assert.Equal(30, settings.PointsForPurchase(300000));
    }

    [Fact]
    public async Task GetBalance_SeparatesActivePendingAndExpiredPoints()
    {
        var now = DateTimeOffset.UtcNow;
        Entry(100, endOn: now.AddDays(10));
        Entry(50, endOn: now.AddDays(3));
        Entry(40, activatedOn: now.AddDays(2));
        Entry(30, endOn: now.AddDays(-1));

        var balance = await CreateService().GetBalance(Customer);

        Assert.Equal((150, 40, 50), (balance.Balance, balance.Pending, balance.ExpiringPoints));
        Assert.Equal(now.AddDays(3), balance.NextExpiry);
    }

    [Fact]
    public async Task Add_FollowsTheActivationDelayUnlessActivatedNow()
    {
        var service = CreateService(new() { ["RewardPoints.ActivationDelay"] = "2", ["RewardPoints.ActivationDelayPeriod"] = "Hours" });

        var delayed = await service.Add(Customer, 10, RewardPointsType.Purchase, 45, activateNow: false);
        var now = await service.Add(Customer, 5, RewardPointsType.Admin, 0, activateNow: true);

        Assert.True(delayed.ActivatedOn > DateTimeOffset.UtcNow.AddHours(1.9));
        Assert.Equal(delayed.ActivatedOn.AddDays(45), delayed.EndOn);
        Assert.Null(now.EndOn);
        var balance = await service.GetBalance(Customer);
        Assert.Equal((5, 10), (balance.Balance, balance.Pending));
    }

    [Fact]
    public async Task Redeem_SpendsTheSoonestExpiringPointsFirst()
    {
        var now = DateTimeOffset.UtcNow;
        var never = Entry(100);
        var later = Entry(100, endOn: now.AddDays(30));
        var soon = Entry(100, endOn: now.AddDays(5));

        var result = await CreateService().Redeem(Customer, 150, 150000, orderId: 9);

        Assert.True(result.Success);
        Assert.Equal((100, 50, 0), (never.RemainingPoints, later.RemainingPoints, soon.RemainingPoints));
        var spent = Assert.Single(_ledger, x => x.Type == RewardPointsType.Redeemed);
        Assert.Equal((-150, 150000m, 9L), (spent.Points, spent.UsedAmount.Value, spent.OrderId.Value));
    }

    [Fact]
    public async Task Redeem_FailsWhenTheBalanceIsTooLow()
    {
        Entry(40);

        var result = await CreateService().Redeem(Customer, 50, 50000, orderId: 9);

        Assert.False(result.Success);
        Assert.DoesNotContain(_ledger, x => x.Type == RewardPointsType.Redeemed);
    }

    [Fact]
    public async Task GetHistory_WritesTheExpiryOfPointsPastTheirEndDate()
    {
        var old = Entry(30, endOn: DateTimeOffset.UtcNow.AddDays(-1));
        old.RemainingPoints = 20;

        var page = await CreateService().GetHistory(Customer, 1, 10);

        Assert.Equal(0, old.RemainingPoints);
        var expired = Assert.Single(_ledger, x => x.Type == RewardPointsType.Expired);
        Assert.Equal(-20, expired.Points);
        Assert.Equal(2, page.TotalCount);
        Assert.Equal("expired", page.Items.Single(x => x.Id == old.Id).State);
    }

    [Fact]
    public async Task AwardForOrder_AwardsOnceAndOnlyRegisteredCustomers()
    {
        var service = CreateService();

        Assert.Equal(20, await service.AwardForOrder(Customer, 9, 250000));
        Assert.Equal(0, await service.AwardForOrder(Customer, 9, 250000));
        Assert.Equal(0, await service.AwardForOrder(Guest, 10, 250000));

        var earned = Assert.Single(_ledger);
        Assert.Equal((RewardPointsType.Purchase, 20, 9L), (earned.Type, earned.Points, earned.OrderId.Value));
    }

    [Fact]
    public async Task ReverseOrder_TakesBackEarnedPointsAndGivesBackSpentPointsOnce()
    {
        var earned = Entry(30, orderId: 9, type: RewardPointsType.Purchase);
        earned.RemainingPoints = 10; // 20 of them were already spent
        var other = Entry(100);
        Entry(-50, orderId: 9, type: RewardPointsType.Redeemed).UsedAmount = 50000;
        var service = CreateService();

        await service.ReverseOrder(Customer, 9);
        await service.ReverseOrder(Customer, 9);

        Assert.Equal((0, 80), (earned.RemainingPoints, other.RemainingPoints));
        var reversed = Assert.Single(_ledger, x => x.Type == RewardPointsType.PurchaseReversed);
        Assert.Equal(-30, reversed.Points);
        var returned = Assert.Single(_ledger, x => x.Type == RewardPointsType.RedeemedReturned);
        Assert.Equal((50, 50, 50000m), (returned.Points, returned.RemainingPoints, returned.UsedAmount.Value));
        Assert.Equal(130, (await service.GetBalance(Customer)).Balance);
    }

    [Fact]
    public async Task Subtract_RefusesMoreThanTheBalance()
    {
        Entry(20);
        var service = CreateService();

        Assert.False((await service.Subtract(Customer, 30, "too much", createdById: 1)).Success);
        Assert.True((await service.Subtract(Customer, 15, "correction", createdById: 1)).Success);
        Assert.Equal(5, (await service.GetBalance(Customer)).Balance);
    }
}
