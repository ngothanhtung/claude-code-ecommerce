using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStoreApi.Controllers;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.Services;

namespace VibeCommerce.Module.Orders.FrontStoreApi.Controllers;

/// <summary>
/// The signed-in customer's affiliate program: apply, links, visits, orders and commissions (customers masked), payouts.
/// Links are built by the client: any store URL plus <c>{linkParameter}={linkValue}</c>. Business failures are 422 with a
/// <c>code</c> (<c>affiliate-*</c>).
/// </summary>
[Authorize]
[Route(Prefix + "/me/affiliate")]
public class AffiliateProgramApiController(IAffiliateProgramService program, IWorkContext workContext, ICurrencyService currencyService) : StoreApiControllerBase
{
    private readonly IAffiliateProgramService _program = program;
    private readonly IWorkContext _workContext = workContext;
    private readonly ICurrencyService _currencyService = currencyService;

    public record MoneyDto(decimal Amount, string Text);

    public record ProgramDto(bool Enabled, string TermsHtml, decimal DefaultCommissionRate, int AttributionDays, int HoldDays, MoneyDto MinimumPayout);

    public record ProfileDto(long Id, string Status, string StatusReason, string FullName, string Email, string Phone, string CountryId,
        long StateOrProvinceId, string FriendlyUrlName, string Channels, string PayoutBankName, string PayoutAccountNumber,
        string PayoutAccountHolder, decimal CommissionRate, DateTimeOffset CreatedOn, DateTimeOffset? ApprovedOn, string LinkParameter, string LinkValue);

    public record BalanceDto(MoneyDto Pending, MoneyDto Available, MoneyDto InPayout, MoneyDto Paid);

    public record PayoutDto(long Id, DateTimeOffset CreatedOn, MoneyDto Amount, string Status, string BankName, string AccountNumber,
        string TransactionReference, string Note, DateTimeOffset? PaidOn, int CommissionCount);

    public record TierDto(long Id, string Name, decimal Rate, MoneyDto MinSales, string Description);

    /// <summary>periodDays: sales of the last N days, 0 = all time; next/remaining null at the top tier or when the store locked the tier.</summary>
    public record TierStatusDto(TierDto Current, TierDto Next, MoneyDto Sales, MoneyDto Remaining, int PeriodDays, bool IsLocked, IList<TierDto> Tiers);

    /// <summary>source: Default, Tier, Affiliate (own rate), Brand, Category, Product; sourceName: the tier, category, brand or product.</summary>
    public record RateDto(decimal Rate, string Source, string SourceName);

    /// <summary>targetType: Category (its subcategories too), Brand, Product; slug for links to the page.</summary>
    public record RateRuleDto(string TargetType, long TargetId, string Name, string Slug, decimal Rate);

    /// <summary>The affiliate's base rate and the rules that beat it for some products (product &gt; category &gt; brand &gt; base).</summary>
    public record RatesDto(RateDto Base, IList<RateRuleDto> Rules);

    /// <summary><c>affiliate</c> is null until the customer applies; status: Pending, Active, Suspended, Rejected.</summary>
    public record AccountDto(ProgramDto Program, bool IsRegistered, bool CanApply, bool CanRequestPayout, ProfileDto Affiliate, BalanceDto Balance,
        PayoutDto OpenPayout, TierStatusDto Tier, RatesDto Rates);

    /// <summary>path: the store page (root-relative); the client shows <c>{its origin}/go/{code}</c>.</summary>
    public record ShortLinkDto(long Id, string Code, string Path, string Name, string Source, int Clicks, DateTimeOffset? LastClickedOn, DateTimeOffset CreatedOn);

    public record DayDto(string Day, int Clicks, int Orders, decimal Commission);

    public record SourceDto(string Source, int Clicks);

    public record DashboardDto(int Days, int Clicks, int Orders, decimal ConversionRate, MoneyDto Sales, MoneyDto Commission, IList<DayDto> Series, IList<SourceDto> Sources);

    /// <summary>kind: Commission, Adjustment (after the payout: negative = taken back); status: Pending, Approved, Paid, Canceled.</summary>
    public record CommissionDto(long Id, string Kind, long OrderId, DateTimeOffset OrderedOn, string Customer, MoneyDto BaseAmount, decimal Rate,
        MoneyDto Amount, string Status, DateTimeOffset? EligibleOn, string Note, long? PayoutId);

    public record CommissionsDto(IList<CommissionDto> Items, int Page, int PageSize, int Total);

    private MoneyDto Money(decimal amount) => new(amount, _currencyService.FormatCurrency(amount));

    private PayoutDto ToDto(AffiliatePayoutLine x) => new(x.Id, x.CreatedOn, Money(x.Amount), x.Status.ToString(), x.BankName, x.AccountNumber,
        x.TransactionReference, x.Note, x.PaidOn, x.CommissionCount);

    private ObjectResult Fail(string error) => Failure(error, _program.Describe(error));

    private TierDto ToDto(AffiliateTierInfo x) => x == null ? null : new(x.Id, x.Name, x.Rate, Money(x.MinSales), x.Description);

    private static ShortLinkDto ToDto(AffiliateShortLinkLine x) => new(x.Id, x.Code, x.Path, x.Name, x.Source, x.Clicks, x.LastClickedOn, x.CreatedOn);

    [HttpGet]
    [ProducesResponseType<AccountDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get()
    {
        var user = await _workContext.GetCurrentUser();
        var account = await _program.GetAccount(user.Id);
        var p = account.Program;
        var a = account.Affiliate;
        var b = account.Balance;
        return Ok(new AccountDto(
            new ProgramDto(p.Enabled, string.IsNullOrWhiteSpace(p.Terms) ? null : p.Terms, p.DefaultCommissionRate, p.AttributionDays, p.HoldDays, Money(p.MinimumPayout)),
            account.IsRegistered, account.CanApply, account.CanRequestPayout,
            a == null ? null : new ProfileDto(a.Id, a.Status.ToString(), a.StatusReason, a.FullName, a.Email, a.Phone, a.CountryId, a.StateOrProvinceId,
                a.FriendlyUrlName, a.Channels, a.PayoutBankName, a.PayoutAccountNumber, a.PayoutAccountHolder, a.CommissionRate, a.CreatedOn, a.ApprovedOn,
                a.LinkParameter, a.LinkValue),
            b == null ? null : new BalanceDto(Money(b.Pending), Money(b.Available), Money(b.InPayout), Money(b.Paid)),
            account.OpenPayout == null ? null : ToDto(account.OpenPayout),
            account.Tier is not { } t ? null : new TierStatusDto(ToDto(t.Current), ToDto(t.Next), Money(t.Sales),
                t.Remaining is { } r ? Money(r) : null, t.PeriodDays, t.IsLocked, [.. t.Tiers.Select(ToDto)]),
            account.Rates is not { } rates ? null : new RatesDto(
                new RateDto(rates.Base.Rate, rates.Base.Source.ToString(), rates.Base.SourceName),
                [.. rates.Rules.Select(x => new RateRuleDto(x.TargetType.ToString(), x.TargetId, x.Name, x.Slug, x.Rate))])));
    }

    /// <summary>Applies to the program (again after a refusal). 204; 422 affiliate-program-closed, -account-required, -already-applied,
    /// -name-required, -phone-required, -province-required, -link-name-invalid, -link-name-taken, -terms-required.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Apply(AffiliateApplicationForm form)
    {
        var user = await _workContext.GetCurrentUser();
        var result = await _program.Apply(user.Id, form);
        return result.Success ? NoContent() : Fail(result.Error);
    }

    /// <summary>Phone, link name, channels and bank details. 204; 422 affiliate-not-found, -phone-required, -link-name-invalid, -link-name-taken.</summary>
    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(AffiliateProfileForm form)
    {
        var user = await _workContext.GetCurrentUser();
        var result = await _program.UpdateProfile(user.Id, form);
        return result.Success ? NoContent() : Fail(result.Error);
    }

    /// <summary>Visits, orders and commissions per store-local day (7–365 days, default 30). 404 when not an affiliate.</summary>
    [HttpGet("dashboard")]
    [ProducesResponseType<DashboardDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Dashboard(int days = 30)
    {
        var user = await _workContext.GetCurrentUser();
        var d = await _program.GetDashboard(user.Id, days);
        if (d == null)
        {
            return NotFound();
        }

        return Ok(new DashboardDto(d.Days, d.Clicks, d.Orders, d.ConversionRate, Money(d.Sales), Money(d.Commission),
            [.. d.Series.Select(x => new DayDto(x.Day.ToString("yyyy-MM-dd"), x.Clicks, x.Orders, x.Commission))],
            [.. d.Sources.Select(x => new SourceDto(x.Source, x.Clicks))]));
    }

    [HttpGet("commissions")]
    [ProducesResponseType<CommissionsDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Commissions(int page = 1, int pageSize = 20)
    {
        var user = await _workContext.GetCurrentUser();
        var result = await _program.GetCommissions(user.Id, page, pageSize);
        return Ok(new CommissionsDto(
            [.. result.Items.Select(x => new CommissionDto(x.Id, x.Kind.ToString(), x.OrderId, x.OrderedOn, x.Customer, Money(x.BaseAmount), x.Rate, Money(x.Amount),
                x.Status.ToString(), x.EligibleOn, x.Note, x.PayoutId))],
            result.Page, result.PageSize, result.Total));
    }

    [HttpGet("payouts")]
    [ProducesResponseType<IList<PayoutDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Payouts()
    {
        var user = await _workContext.GetCurrentUser();
        return Ok((await _program.GetPayouts(user.Id)).Select(ToDto).ToList());
    }

    /// <summary>Asks for a payout of every available commission. 201 { id }; 422 affiliate-not-found, -not-active,
    /// -payout-info-required, -payout-open, -nothing-to-pay, -payout-minimum.</summary>
    [HttpPost("payouts")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> RequestPayout()
    {
        var user = await _workContext.GetCurrentUser();
        var result = await _program.RequestPayout(user.Id);
        return result.Success ? StatusCode(StatusCodes.Status201Created, new { id = result.Value }) : Fail(result.Error == ResultErrors.NotFound ? AffiliateErrors.NotAffiliate : result.Error);
    }

    [HttpGet("short-links")]
    [ProducesResponseType<IList<ShortLinkDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ShortLinks()
    {
        var user = await _workContext.GetCurrentUser();
        return Ok((await _program.GetShortLinks(user.Id)).Select(ToDto).ToList());
    }

    /// <summary>
    /// A short link to a store page { url (root-relative path: the client checks it is on its own origin), name, source }.
    /// 201 link; 422 affiliate-not-found, -not-active, -short-link-url-invalid, -short-link-limit.
    /// </summary>
    [HttpPost("short-links")]
    [ProducesResponseType<ShortLinkDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CreateShortLink(AffiliateShortLinkForm form)
    {
        var user = await _workContext.GetCurrentUser();
        var result = await _program.CreateShortLink(user.Id, form, storeHost: null);
        return result.Success ? StatusCode(StatusCodes.Status201Created, ToDto(result.Value)) : Fail(result.Error);
    }

    [HttpDelete("short-links/{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteShortLink(long id)
    {
        var user = await _workContext.GetCurrentUser();
        var result = await _program.DeleteShortLink(user.Id, id);
        return result.Success ? NoContent() : NotFound();
    }
}
