using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Templates;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Templates;

namespace VibeCommerce.Module.Orders.Services;

/// <summary>Emails to affiliates. They never fail the caller: mail errors are only logged.</summary>
public interface IAffiliateEmailService
{
    Task ApplicationApproved(Affiliate affiliate);

    Task ApplicationRejected(Affiliate affiliate);

    Task PayoutPaid(AffiliatePayout payout);

    Task PayoutRejected(AffiliatePayout payout);

    /// <summary>The affiliate moved up to <paramref name="tier"/>.</summary>
    Task TierUpgraded(long affiliateId, AffiliateTier tier);
}

public class AffiliateEmailService(
    IEmailSender emailSender,
    ITemplateRenderer templateRenderer,
    ICurrencyService currencyService,
    IRepository<Affiliate> affiliateRepository,
    IStringLocalizerFactory localizerFactory,
    IConfiguration configuration,
    ILogger<AffiliateEmailService> logger) : IAffiliateEmailService
{
    private readonly IEmailSender _emailSender = emailSender;
    private readonly ITemplateRenderer _templateRenderer = templateRenderer;
    private readonly ICurrencyService _currencyService = currencyService;
    private readonly IRepository<Affiliate> _affiliateRepository = affiliateRepository;
    private readonly IStringLocalizer _localizer = localizerFactory.Create(null);
    private readonly IConfiguration _configuration = configuration;
    private readonly ILogger _logger = logger;

    private string AffiliatePageUrl => (_configuration["FrontStore:BaseUrl"] ?? "").TrimEnd('/') + "/user/affiliate";

    public async Task ApplicationApproved(Affiliate affiliate)
    {
        var (email, name) = await Contact(affiliate.Id);
        await Send(email, _localizer["Your affiliate application was approved"], name,
            [_localizer["Welcome to our affiliate program. Share your link: you earn a commission on the orders of the customers you bring."]],
            [], _localizer["Get your affiliate link"]);
    }

    public async Task ApplicationRejected(Affiliate affiliate)
    {
        var (email, name) = await Contact(affiliate.Id);
        var paragraphs = new List<string> { _localizer["We are sorry, we cannot accept your affiliate application at the moment."] };
        if (!string.IsNullOrWhiteSpace(affiliate.StatusReason))
        {
            paragraphs.Add(_localizer["Reason: {0}", affiliate.StatusReason]);
        }

        await Send(email, _localizer["Your affiliate application"], name, paragraphs, [], _localizer["Open the affiliate page"]);
    }

    public async Task PayoutPaid(AffiliatePayout payout)
    {
        var (email, name) = await Contact(payout.AffiliateId);
        var rows = new List<(string, string)>
        {
            (_localizer["Amount"], _currencyService.FormatCurrency(payout.Amount)),
            (_localizer["Bank account"], $"{payout.BankName} · {payout.AccountNumber}")
        };
        if (!string.IsNullOrWhiteSpace(payout.TransactionReference))
        {
            rows.Add((_localizer["Transaction reference"], payout.TransactionReference));
        }

        var paragraphs = new List<string> { _localizer["We transferred your affiliate commissions."] };
        if (!string.IsNullOrWhiteSpace(payout.Note))
        {
            paragraphs.Add(payout.Note);
        }

        await Send(email, _localizer["Payout #{0} was paid", payout.Id], name, paragraphs, rows, _localizer["See your commissions"]);
    }

    public async Task PayoutRejected(AffiliatePayout payout)
    {
        var (email, name) = await Contact(payout.AffiliateId);
        await Send(email, _localizer["Payout #{0} was declined", payout.Id], name,
            [_localizer["Your payout request was declined. The commissions are available again."], _localizer["Reason: {0}", payout.Note]],
            [(_localizer["Amount"], _currencyService.FormatCurrency(payout.Amount))], _localizer["See your commissions"]);
    }

    public async Task TierUpgraded(long affiliateId, AffiliateTier tier)
    {
        var (email, name) = await Contact(affiliateId);
        var paragraphs = new List<string> { _localizer["Congratulations! Your sales moved you up to the {0} tier.", tier.Name] };
        if (!string.IsNullOrWhiteSpace(tier.Description))
        {
            paragraphs.Add(tier.Description);
        }

        await Send(email, _localizer["You reached the {0} tier", tier.Name], name, paragraphs,
            [(_localizer["Commission"], $"{tier.Rate:0.##}%")], _localizer["Open the affiliate page"]);
    }

    /// <summary>The affiliate's email (or its account's) and contact name.</summary>
    private async Task<(string Email, string Name)> Contact(long affiliateId)
    {
        var contact = await _affiliateRepository.Query().Where(x => x.Id == affiliateId)
            .Select(x => new { x.Email, AccountEmail = x.User.Email, x.Address.ContactName })
            .FirstOrDefaultAsync();
        return contact == null ? (null, null) : (contact.Email ?? contact.AccountEmail, contact.ContactName);
    }

    private async Task Send(string to, string subject, string name, IList<string> paragraphs, IList<(string, string)> rows, string linkText)
    {
        if (string.IsNullOrWhiteSpace(to))
        {
            return;
        }

        try
        {
            var body = await _templateRenderer.RenderAsync<AffiliateEmail>(new Dictionary<string, object>
            {
                [nameof(AffiliateEmail.Title)] = subject,
                [nameof(AffiliateEmail.Greeting)] = string.IsNullOrWhiteSpace(name) ? null : _localizer["Hello {0},", name].Value,
                [nameof(AffiliateEmail.Paragraphs)] = paragraphs,
                [nameof(AffiliateEmail.Rows)] = rows,
                [nameof(AffiliateEmail.LinkUrl)] = AffiliatePageUrl,
                [nameof(AffiliateEmail.LinkText)] = linkText
            });
            await _emailSender.SendEmailAsync(to, subject, body, true);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not send the affiliate email \"{Subject}\" to {Email}", subject, to);
        }
    }
}
