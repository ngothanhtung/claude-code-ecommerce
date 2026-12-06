using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Templates;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.Templates;
using VibeCommerce.Module.Pricing.Models;

namespace VibeCommerce.Module.Orders.Services;

/// <summary>The gift card email to the recipient (code, value, message from the sender).</summary>
public interface IGiftCardEmailService
{
    /// <summary>Sends the email and marks the card notified; false (logged) when it has no code/recipient email or sending failed.</summary>
    Task<bool> NotifyRecipient(GiftCard card);
}

public class GiftCardEmailService(
    IEmailSender emailSender,
    ITemplateRenderer templateRenderer,
    ICurrencyService currencyService,
    IRepository<GiftCard> giftCardRepository,
    IStringLocalizerFactory localizerFactory,
    IConfiguration configuration,
    ILogger<GiftCardEmailService> logger) : IGiftCardEmailService
{
    private readonly IEmailSender _emailSender = emailSender;
    private readonly ITemplateRenderer _templateRenderer = templateRenderer;
    private readonly ICurrencyService _currencyService = currencyService;
    private readonly IRepository<GiftCard> _giftCardRepository = giftCardRepository;
    private readonly IStringLocalizer _localizer = localizerFactory.Create(null);
    private readonly IConfiguration _configuration = configuration;
    private readonly ILogger<GiftCardEmailService> _logger = logger;

    public async Task<bool> NotifyRecipient(GiftCard card)
    {
        if (string.IsNullOrEmpty(card.Code) || string.IsNullOrEmpty(card.RecipientEmail))
        {
            return false;
        }

        var subject = string.IsNullOrEmpty(card.SenderName)
            ? _localizer["You received a gift card"].Value
            : _localizer["{0} sent you a gift card", card.SenderName].Value;
        try
        {
            var body = await _templateRenderer.RenderAsync<GiftCardEmail>(new Dictionary<string, object>
            {
                [nameof(GiftCardEmail.Card)] = card,
                [nameof(GiftCardEmail.AmountText)] = _currencyService.FormatCurrency(card.RemainingAmount),
                [nameof(GiftCardEmail.StoreUrl)] = _configuration["FrontStore:BaseUrl"]
            });
            await _emailSender.SendEmailAsync(card.RecipientEmail, subject, body, true);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not send the gift card email to {Email}", card.RecipientEmail);
            return false;
        }

        card.IsRecipientNotified = true;
        card.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _giftCardRepository.SaveChangesAsync();
        return true;
    }
}
