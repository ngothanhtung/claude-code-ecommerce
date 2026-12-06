using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Pricing.Models;

namespace VibeCommerce.Module.Pricing.Services;

public class GiftCardService(IRepository<GiftCard> giftCardRepository, IRepository<GiftCardUsage> usageRepository, IConfiguration configuration) : IGiftCardService
{
    // No 0/O, 1/I/L: codes are typed from paper cards too.
    private const string CodeAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    private readonly IRepository<GiftCard> _giftCardRepository = giftCardRepository;
    private readonly IRepository<GiftCardUsage> _usageRepository = usageRepository;
    private readonly IConfiguration _configuration = configuration;

    public GiftCardSettings Settings => GiftCardSettings.Read(_configuration);

    public Task<GiftCard> FindByCode(string code)
    {
        var normalized = GiftCardCodes.Normalize(code);
        return normalized == null ? Task.FromResult<GiftCard>(null) : _giftCardRepository.Query().FirstOrDefaultAsync(x => x.Code == normalized);
    }

    public async Task<Result<GiftCard>> ValidateForUse(string code)
    {
        var card = await FindByCode(code);
        if (card == null)
        {
            return Result.Fail<GiftCard>("gift-card-not-found");
        }

        if (!card.IsActivated)
        {
            return Result.Fail<GiftCard>("gift-card-inactive");
        }

        return card.RemainingAmount <= 0 ? Result.Fail<GiftCard>("gift-card-empty") : Result.Ok(card);
    }

    public async Task<Result<GiftCardBalance>> CheckBalance(string code)
    {
        var card = await FindByCode(code);
        if (card == null)
        {
            return Result.Fail<GiftCardBalance>("gift-card-not-found");
        }

        return card.IsActivated
            ? Result.Ok(new GiftCardBalance(card.Code, card.Amount, card.RemainingAmount))
            : Result.Fail<GiftCardBalance>("gift-card-inactive");
    }

    public async Task<IList<AppliedGiftCard>> Apply(IEnumerable<string> codes, decimal total)
    {
        var normalized = codes.Select(GiftCardCodes.Normalize).Where(x => x != null).Distinct().ToList();
        if (normalized.Count == 0)
        {
            return [];
        }

        var cards = await _giftCardRepository.Query()
            .Where(x => normalized.Contains(x.Code) && x.IsActivated && x.RemainingAmount > 0)
            .Select(x => new { x.Id, x.Code, x.RemainingAmount })
            .ToListAsync();
        var left = Math.Max(0, total);
        var applied = new List<AppliedGiftCard>();
        foreach (var code in normalized)
        {
            var card = cards.FirstOrDefault(x => x.Code == code);
            if (card == null)
            {
                continue;
            }

            var amount = Math.Min(card.RemainingAmount, left);
            left -= amount;
            applied.Add(new AppliedGiftCard(card.Id, card.Code, amount, card.RemainingAmount));
        }

        return applied;
    }

    public async Task<Result> Use(long orderId, IEnumerable<AppliedGiftCard> applied)
    {
        var spending = applied.Where(x => x.Amount > 0).ToList();
        if (spending.Count == 0)
        {
            return Result.Ok();
        }

        var ids = spending.Select(x => x.GiftCardId).ToList();
        var cards = await _giftCardRepository.Query().Where(x => ids.Contains(x.Id)).ToListAsync();
        foreach (var use in spending)
        {
            var card = cards.FirstOrDefault(x => x.Id == use.GiftCardId);
            // The balance shown at checkout must still be there.
            if (card == null || !card.IsActivated || card.RemainingAmount != use.RemainingAmount)
            {
                return Result.Fail("gift-card-changed");
            }

            card.RemainingAmount -= use.Amount;
            card.LatestUpdatedOn = DateTimeOffset.UtcNow;
            _usageRepository.Add(new GiftCardUsage { GiftCardId = card.Id, OrderId = orderId, UsedAmount = use.Amount });
        }

        try
        {
            await _giftCardRepository.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Another order spent the card at the same time.
            return Result.Fail("gift-card-changed");
        }

        return Result.Ok();
    }

    public async Task<IList<GiftCardOrderUsage>> ForOrder(long orderId) =>
        await _usageRepository.Query()
            .Where(x => x.OrderId == orderId)
            .OrderBy(x => x.Id)
            .Select(x => new GiftCardOrderUsage(x.GiftCardId, x.GiftCard.Code, x.UsedAmount, x.ReturnedOn != null))
            .ToListAsync();

    public async Task<IList<GiftCard>> PurchasedWithOrder(long orderId) =>
        await _giftCardRepository.Query().AsNoTracking().Where(x => x.PurchasedWithOrderId == orderId).OrderBy(x => x.Id).ToListAsync();

    public async Task ReturnOrderUsage(long orderId)
    {
        var usages = await _usageRepository.Query().Include(x => x.GiftCard).Where(x => x.OrderId == orderId && x.ReturnedOn == null).ToListAsync();
        if (usages.Count == 0)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        foreach (var usage in usages)
        {
            usage.ReturnedOn = now;
            usage.GiftCard.RemainingAmount += usage.UsedAmount;
            usage.GiftCard.LatestUpdatedOn = now;
        }

        await _usageRepository.SaveChangesAsync();
    }

    public async Task<IList<GiftCard>> CreatePurchased(long orderId, IEnumerable<PurchasedGiftCards> lines)
    {
        if (await _giftCardRepository.Query().AnyAsync(x => x.PurchasedWithOrderId == orderId))
        {
            return [];
        }

        var created = new List<GiftCard>();
        foreach (var line in lines)
        {
            for (var i = 0; i < line.Quantity; i++)
            {
                var card = new GiftCard
                {
                    Type = line.Type,
                    Amount = line.Amount,
                    RemainingAmount = line.Amount,
                    PurchasedWithOrderId = orderId,
                    PurchasedWithOrderItemId = line.OrderItemId,
                    RecipientName = line.Info?.RecipientName,
                    RecipientEmail = line.Info?.RecipientEmail,
                    SenderName = line.Info?.SenderName,
                    SenderEmail = line.Info?.SenderEmail,
                    Message = line.Info?.Message
                };
                _giftCardRepository.Add(card);
                created.Add(card);
            }
        }

        if (created.Count > 0)
        {
            await _giftCardRepository.SaveChangesAsync();
        }

        return created;
    }

    public async Task<IList<GiftCard>> ActivateForOrder(long orderId)
    {
        var cards = await _giftCardRepository.Query().Where(x => x.PurchasedWithOrderId == orderId && !x.IsActivated).ToListAsync();
        foreach (var card in cards)
        {
            card.IsActivated = true;
            card.Code ??= await GenerateCode(cards.Select(x => x.Code));
            card.LatestUpdatedOn = DateTimeOffset.UtcNow;
        }

        if (cards.Count > 0)
        {
            await _giftCardRepository.SaveChangesAsync();
        }

        return cards;
    }

    public async Task DeactivateForOrder(long orderId)
    {
        var cards = await _giftCardRepository.Query().Where(x => x.PurchasedWithOrderId == orderId && x.IsActivated).ToListAsync();
        foreach (var card in cards)
        {
            card.IsActivated = false;
            card.LatestUpdatedOn = DateTimeOffset.UtcNow;
        }

        if (cards.Count > 0)
        {
            await _giftCardRepository.SaveChangesAsync();
        }
    }

    public Task<string> GenerateCode() => GenerateCode([]);

    private async Task<string> GenerateCode(IEnumerable<string> taken)
    {
        while (true)
        {
            var chars = new char[16];
            for (var i = 0; i < chars.Length; i++)
            {
                chars[i] = CodeAlphabet[RandomNumberGenerator.GetInt32(CodeAlphabet.Length)];
            }

            var code = string.Join('-', Enumerable.Range(0, 4).Select(i => new string(chars, i * 4, 4)));
            if (!taken.Contains(code) && !await _giftCardRepository.Query().AnyAsync(x => x.Code == code))
            {
                return code;
            }
        }
    }
}
