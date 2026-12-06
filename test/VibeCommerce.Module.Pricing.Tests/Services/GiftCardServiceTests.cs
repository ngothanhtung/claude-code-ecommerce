using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MockQueryable.Moq;
using Moq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Pricing.Models;
using VibeCommerce.Module.Pricing.Services;
using Xunit;

namespace VibeCommerce.Module.Pricing.Tests.Services;

public class GiftCardServiceTests
{
    private readonly List<GiftCard> _cards = [];
    private readonly List<GiftCardUsage> _usages = [];
    private bool _concurrencyConflict;

    private static void SetId(EntityBaseWithTypedId<long> entity, long id) =>
        typeof(EntityBaseWithTypedId<long>).GetProperty(nameof(EntityBase.Id))!.SetValue(entity, id);

    private GiftCardService CreateService()
    {
        var cards = new Mock<IRepository<GiftCard>>();
        cards.Setup(r => r.Query()).Returns(() => _cards.ToList().BuildMock());
        cards.Setup(r => r.Add(It.IsAny<GiftCard>())).Callback<GiftCard>(card =>
        {
            SetId(card, _cards.Count + 1L);
            _cards.Add(card);
        });
        cards.Setup(r => r.SaveChangesAsync()).Returns(() => _concurrencyConflict ? throw new DbUpdateConcurrencyException("conflict") : Task.CompletedTask);

        var usages = new Mock<IRepository<GiftCardUsage>>();
        usages.Setup(r => r.Query()).Returns(() => _usages.ToList().BuildMock());
        usages.Setup(r => r.Add(It.IsAny<GiftCardUsage>())).Callback<GiftCardUsage>(usage =>
        {
            SetId(usage, _usages.Count + 1L);
            usage.GiftCard = _cards.Single(x => x.Id == usage.GiftCardId);
            _usages.Add(usage);
        });

        return new GiftCardService(cards.Object, usages.Object, new ConfigurationBuilder().Build());
    }

    private GiftCard Card(string code, decimal amount, decimal? remaining = null, bool activated = true, long? orderId = null)
    {
        var card = new GiftCard { Code = code, Amount = amount, RemainingAmount = remaining ?? amount, IsActivated = activated, PurchasedWithOrderId = orderId };
        SetId(card, _cards.Count + 1L);
        _cards.Add(card);
        return card;
    }

    [Fact]
    public async Task ValidateForUse_FindsTheCodeWhateverItsCase()
    {
        Card("ABCD-1234", 100000);
        Card("OFF-0000", 100000, activated: false);
        Card("EMPTY-0000", 100000, remaining: 0);
        var service = CreateService();

        Assert.True((await service.ValidateForUse(" abcd-1234 ")).Success);
        Assert.Equal("gift-card-inactive", (await service.ValidateForUse("off-0000")).Error);
        Assert.Equal("gift-card-empty", (await service.ValidateForUse("EMPTY-0000")).Error);
        Assert.Equal("gift-card-not-found", (await service.ValidateForUse("nope")).Error);
        // An empty card still shows its balance.
        Assert.Equal(0, (await service.CheckBalance("empty-0000")).Value.RemainingAmount);
    }

    [Fact]
    public async Task Apply_PaysInTheOrderEnteredUpToTheTotal()
    {
        Card("FIRST", 300000);
        Card("SECOND", 500000, remaining: 200000);
        Card("UNUSED", 100000);
        Card("OFF", 100000, activated: false);

        var applied = await CreateService().Apply(["second", "FIRST", "UNUSED", "OFF", "unknown"], 450000);

        Assert.Equal(["SECOND", "FIRST", "UNUSED"], applied.Select(x => x.Code));
        Assert.Equal([200000m, 250000m, 0m], applied.Select(x => x.Amount));
        Assert.Equal(50000m, applied[1].RemainingAfter);
    }

    [Fact]
    public async Task Use_SpendsTheCardsAndRecordsTheOrder()
    {
        var first = Card("FIRST", 300000);
        var service = CreateService();
        var applied = await service.Apply(["FIRST"], 120000);

        var result = await service.Use(9, applied);

        Assert.True(result.Success);
        Assert.Equal(180000, first.RemainingAmount);
        var usage = Assert.Single(_usages);
        Assert.Equal((9L, 120000m), (usage.OrderId, usage.UsedAmount));
    }

    [Fact]
    public async Task Use_FailsWhenTheBalanceChangedSinceCheckout()
    {
        var card = Card("FIRST", 300000);
        var service = CreateService();
        var applied = await service.Apply(["FIRST"], 120000);
        card.RemainingAmount = 100000; // another order spent part of it

        Assert.Equal("gift-card-changed", (await service.Use(9, applied)).Error);
    }

    [Fact]
    public async Task Use_FailsOnAConcurrentSpend()
    {
        Card("FIRST", 300000);
        var service = CreateService();
        var applied = await service.Apply(["FIRST"], 120000);
        _concurrencyConflict = true;

        Assert.Equal("gift-card-changed", (await service.Use(9, applied)).Error);
    }

    [Fact]
    public async Task ReturnOrderUsage_GivesTheMoneyBackOnce()
    {
        var card = Card("FIRST", 300000);
        var service = CreateService();
        await service.Use(9, await service.Apply(["FIRST"], 120000));

        await service.ReturnOrderUsage(9);
        await service.ReturnOrderUsage(9);

        Assert.Equal(300000, card.RemainingAmount);
        Assert.NotNull(Assert.Single(_usages).ReturnedOn);
        Assert.True(Assert.Single(await service.ForOrder(9)).Returned);
    }

    [Fact]
    public async Task CreatePurchased_CreatesOneCardPerUnitOnce()
    {
        var service = CreateService();
        var info = new GiftCardInfo { RecipientName = "Lan", RecipientEmail = "lan@example.com" };
        PurchasedGiftCards[] lines = [new(5, GiftCardType.Virtual, 200000, 2, info), new(6, GiftCardType.Physical, 500000, 1, null)];

        var created = await service.CreatePurchased(9, lines);
        var again = await service.CreatePurchased(9, lines);

        Assert.Equal(3, created.Count);
        Assert.Empty(again);
        Assert.All(created, x => Assert.False(x.IsActivated));
        Assert.All(created, x => Assert.Null(x.Code));
        Assert.Equal(["Lan", "Lan", null], created.Select(x => x.RecipientName));
        Assert.Equal([200000m, 200000m, 500000m], created.Select(x => x.RemainingAmount));
    }

    [Fact]
    public async Task ActivateForOrder_GivesEachCardAUniqueCode()
    {
        Card(null, 200000, activated: false, orderId: 9);
        Card(null, 200000, activated: false, orderId: 9);
        var kept = Card("KEEP-CODE", 200000, activated: false, orderId: 9);
        var other = Card(null, 200000, activated: false, orderId: 10);
        var service = CreateService();

        var activated = await service.ActivateForOrder(9);
        await service.DeactivateForOrder(9);

        Assert.Equal(3, activated.Count);
        Assert.Equal("KEEP-CODE", kept.Code);
        var codes = activated.Select(x => x.Code).ToList();
        Assert.Equal(3, codes.Distinct().Count());
        Assert.All(codes.Where(x => x != "KEEP-CODE"), x => Assert.Matches("^[A-Z2-9]{4}-[A-Z2-9]{4}-[A-Z2-9]{4}-[A-Z2-9]{4}$", x));
        Assert.All(activated, x => Assert.False(x.IsActivated));
        Assert.False(other.IsActivated);
        Assert.Null(other.Code);
    }

    [Fact]
    public void GiftCardInfo_NormalizesAndChecksTheEmails()
    {
        Assert.Null(new GiftCardInfo { RecipientName = "  " }.Normalize());
        var info = new GiftCardInfo { RecipientName = " Lan ", RecipientEmail = "lan@example" }.Normalize();
        Assert.Equal("Lan", info.RecipientName);
        Assert.Equal("gift-card-recipient-email-invalid", info.Validate());
        Assert.Null(new GiftCardInfo { RecipientEmail = "lan@example.com", SenderEmail = "me@example.vn" }.Validate());
        Assert.Equal("gift-card-sender-email-invalid", new GiftCardInfo { SenderEmail = "me" }.Validate());
    }

    [Fact]
    public void Codes_AreParsedAndJoinedWithoutDuplicates()
    {
        Assert.Equal(["A", "B"], GiftCardCodes.Parse(" A ,B,,A"));
        Assert.Equal("A,B", GiftCardCodes.Join(["A", "B", "A", null]));
        Assert.Null(GiftCardCodes.Join([]));
    }
}
