using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Orders.Services;

/// <summary>Application form of the storefront affiliate page.</summary>
public class AffiliateApplicationForm
{
    public string FullName { get; set; }

    public string Phone { get; set; }

    public string CountryId { get; set; }

    public long? StateOrProvinceId { get; set; }

    /// <summary>Wished name for <c>?affiliate=</c>; empty = only the id link.</summary>
    public string FriendlyUrlName { get; set; }

    /// <summary>Where the applicant will promote the store.</summary>
    public string Channels { get; set; }

    public string PayoutBankName { get; set; }

    public string PayoutAccountNumber { get; set; }

    public string PayoutAccountHolder { get; set; }

    public bool AcceptTerms { get; set; }
}

/// <summary>What an affiliate can change on its storefront page.</summary>
public class AffiliateProfileForm
{
    public string Phone { get; set; }

    public string FriendlyUrlName { get; set; }

    public string Channels { get; set; }

    public string PayoutBankName { get; set; }

    public string PayoutAccountNumber { get; set; }

    public string PayoutAccountHolder { get; set; }
}

/// <summary>A short link to create: a store page (absolute URL on the storefront or a root-relative path), a label and a source.</summary>
public class AffiliateShortLinkForm
{
    public string Url { get; set; }

    public string Name { get; set; }

    /// <summary>Added as <c>utm_source</c> (letters, digits, - _ .); empty = none.</summary>
    public string Source { get; set; }
}

public sealed record AffiliateShortLinkLine(long Id, string Code, string Path, string Name, string Source, int Clicks, DateTimeOffset? LastClickedOn, DateTimeOffset CreatedOn);

public sealed record AffiliateTierInfo(long Id, string Name, decimal Rate, decimal MinSales, string Description)
{
    public static AffiliateTierInfo From(AffiliateTier tier) => tier == null ? null : new(tier.Id, tier.Name, tier.Rate, tier.MinSales, tier.Description);
}

/// <summary>The affiliate's tier, the next one and the approved sales counted (<see cref="PeriodDays"/>: 0 = all time).</summary>
public sealed record AffiliateTierStatus(AffiliateTierInfo Current, AffiliateTierInfo Next, decimal Sales, decimal? Remaining, int PeriodDays,
    bool IsLocked, IList<AffiliateTierInfo> Tiers);

/// <summary>What the affiliate earns: its base rate and the category / brand / product rules of published targets.</summary>
public sealed record AffiliateRates(AffiliateLineRate Base, IList<AffiliateRateRule> Rules);

public sealed record AffiliateProgramInfo(bool Enabled, string Terms, decimal DefaultCommissionRate, int AttributionDays, int HoldDays, decimal MinimumPayout);

public sealed class AffiliateProfile
{
    public long Id { get; init; }

    public AffiliateStatus Status { get; init; }

    public string StatusReason { get; init; }

    public string FullName { get; init; }

    public string Email { get; init; }

    public string Phone { get; init; }

    public string CountryId { get; init; }

    public long StateOrProvinceId { get; init; }

    public string FriendlyUrlName { get; init; }

    public string Channels { get; init; }

    public string PayoutBankName { get; init; }

    public string PayoutAccountNumber { get; init; }

    public string PayoutAccountHolder { get; init; }

    /// <summary>The percent this affiliate earns (its own rate or the default).</summary>
    public decimal CommissionRate { get; init; }

    public DateTimeOffset CreatedOn { get; init; }

    public DateTimeOffset? ApprovedOn { get; init; }

    /// <summary>Query parameter of the affiliate's links and its value (<c>affiliate=name</c>, else <c>affiliateid=12</c>).</summary>
    public string LinkParameter { get; init; }

    public string LinkValue { get; init; }
}

public sealed record AffiliatePayoutLine(long Id, DateTimeOffset CreatedOn, decimal Amount, AffiliatePayoutStatus Status, string BankName,
    string AccountNumber, string TransactionReference, string Note, DateTimeOffset? PaidOn, int CommissionCount);

public sealed class AffiliateAccount
{
    public AffiliateProgramInfo Program { get; init; }

    /// <summary>A registered account (guests cannot apply).</summary>
    public bool IsRegistered { get; init; }

    /// <summary>Null when the customer has not applied.</summary>
    public AffiliateProfile Affiliate { get; init; }

    public AffiliateBalance Balance { get; init; }

    /// <summary>The payout being processed, if any.</summary>
    public AffiliatePayoutLine OpenPayout { get; init; }

    /// <summary>Null when the customer is not an affiliate or the store has no tiers.</summary>
    public AffiliateTierStatus Tier { get; init; }

    /// <summary>Null when the customer is not an affiliate.</summary>
    public AffiliateRates Rates { get; init; }

    public bool CanApply { get; init; }

    public bool CanRequestPayout { get; init; }
}

public sealed record AffiliateDayStat(DateOnly Day, int Clicks, int Orders, decimal Commission);

public sealed record AffiliateSourceStat(string Source, int Clicks);

/// <summary>Visits, orders and commissions of the last <see cref="Days"/> store-local days (canceled commissions excluded).</summary>
public sealed record AffiliateDashboard(int Days, int Clicks, int Orders, decimal ConversionRate, decimal Sales, decimal Commission,
    IList<AffiliateDayStat> Series, IList<AffiliateSourceStat> Sources);

/// <summary>A commission (or an adjustment after payout) as the affiliate sees it: the customer's name is masked.</summary>
public sealed record AffiliateCommissionLine(long Id, AffiliateCommissionKind Kind, long OrderId, DateTimeOffset OrderedOn, string Customer, decimal BaseAmount, decimal Rate,
    decimal Amount, AffiliateCommissionStatus Status, DateTimeOffset? EligibleOn, string Note, long? PayoutId);

public sealed record AffiliatePage<T>(IList<T> Items, int Page, int PageSize, int Total);

/// <summary>The affiliate program as a customer sees it (storefront page and Store API <c>me/affiliate</c>).</summary>
public interface IAffiliateProgramService
{
    Task<AffiliateAccount> GetAccount(long userId);

    /// <summary>Applies (or applies again after a refusal); active right away when the program auto-approves.</summary>
    Task<Result> Apply(long userId, AffiliateApplicationForm form);

    Task<Result> UpdateProfile(long userId, AffiliateProfileForm form);

    /// <summary>Null when the customer is not an affiliate.</summary>
    Task<AffiliateDashboard> GetDashboard(long userId, int days);

    Task<AffiliatePage<AffiliateCommissionLine>> GetCommissions(long userId, int page, int pageSize);

    Task<IList<AffiliatePayoutLine>> GetPayouts(long userId);

    Task<Result<long>> RequestPayout(long userId);

    Task<IList<AffiliateShortLinkLine>> GetShortLinks(long userId);

    /// <summary>A short link to a store page; <paramref name="storeHost"/> = host absolute URLs must be on (null = only paths).</summary>
    Task<Result<AffiliateShortLinkLine>> CreateShortLink(long userId, AffiliateShortLinkForm form, string storeHost);

    Task<Result> DeleteShortLink(long userId, long id);

    /// <summary>Message for an <see cref="AffiliateErrors"/> code (or the text itself).</summary>
    string Describe(string error);
}

public class AffiliateProgramService(
    IRepository<Affiliate> affiliateRepository,
    IRepository<User> userRepository,
    IRepository<StateOrProvince> stateRepository,
    IRepository<AffiliateCommission> commissionRepository,
    IRepository<AffiliatePayout> payoutRepository,
    IRepository<AffiliateClickStat> clickRepository,
    IRepository<AffiliateShortLink> shortLinkRepository,
    IAffiliateCommissionService commissions,
    IAffiliateTierService tiers,
    IAffiliateRateResolver rates,
    IStringLocalizerFactory localizerFactory) : IAffiliateProgramService
{
    private const long GuestRoleId = 3;
    private const int MaxShortLinks = 200;
    private const string ShortCodeAlphabet = "abcdefghjkmnpqrstuvwxyz23456789";

    private readonly IRepository<Affiliate> _affiliateRepository = affiliateRepository;
    private readonly IRepository<User> _userRepository = userRepository;
    private readonly IRepository<StateOrProvince> _stateRepository = stateRepository;
    private readonly IRepository<AffiliateCommission> _commissionRepository = commissionRepository;
    private readonly IRepository<AffiliatePayout> _payoutRepository = payoutRepository;
    private readonly IRepository<AffiliateClickStat> _clickRepository = clickRepository;
    private readonly IRepository<AffiliateShortLink> _shortLinkRepository = shortLinkRepository;
    private readonly IAffiliateCommissionService _commissions = commissions;
    private readonly IAffiliateTierService _tiers = tiers;
    private readonly IAffiliateRateResolver _rates = rates;
    private readonly IStringLocalizer _localizer = localizerFactory.Create(null);

    /// <summary>"Nguyễn Văn An" → "N*** V*** A***": affiliates never see who their customers are.</summary>
    public static string MaskName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "***";
        }

        return string.Join(' ', name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => char.ToUpperInvariant(w[0]) + "***"));
    }

    /// <summary>"0123456789" → "•••• 6789".</summary>
    public static string MaskAccount(string number)
    {
        if (string.IsNullOrWhiteSpace(number))
        {
            return null;
        }

        var digits = number.Trim();
        return digits.Length <= 4 ? digits : "•••• " + digits[^4..];
    }

    private Task<Affiliate> FindOwn(long userId) =>
        _affiliateRepository.Query().Include(x => x.Address).Include(x => x.Tier).FirstOrDefaultAsync(x => x.UserId == userId && !x.IsDeleted);

    private AffiliateProgramInfo Program()
    {
        var settings = _commissions.Settings;
        return new AffiliateProgramInfo(settings.Enabled, settings.Terms, settings.DefaultCommissionRate, settings.AttributionDays,
            settings.HoldDays, settings.MinimumPayout);
    }

    public async Task<AffiliateAccount> GetAccount(long userId)
    {
        var program = Program();
        var isRegistered = await _userRepository.Query().AnyAsync(x => x.Id == userId && !x.IsDeleted && x.Roles.Any(r => r.RoleId != GuestRoleId));
        var affiliate = await FindOwn(userId);
        if (affiliate == null)
        {
            return new AffiliateAccount { Program = program, IsRegistered = isRegistered, CanApply = program.Enabled && isRegistered };
        }

        var balance = await _commissions.GetBalance(affiliate.Id);
        if (await _tiers.Refresh(affiliate.Id))
        {
            affiliate = await FindOwn(userId);
        }

        var openPayout = (await Payouts(affiliate.Id)).FirstOrDefault(x => x.Status is AffiliatePayoutStatus.Requested or AffiliatePayoutStatus.Processing);
        var canPay = affiliate.Status is AffiliateStatus.Active or AffiliateStatus.Suspended;
        var baseRate = _rates.BaseRate(affiliate, _commissions.Settings);
        return new AffiliateAccount
        {
            Program = program,
            IsRegistered = isRegistered,
            Affiliate = ToProfile(affiliate),
            Balance = balance,
            OpenPayout = openPayout,
            Tier = await TierStatus(affiliate.Id),
            Rates = new AffiliateRates(baseRate, [.. (await _rates.ListRules()).Where(x => x.IsPublished)]),
            CanApply = program.Enabled && isRegistered && affiliate.Status == AffiliateStatus.Rejected,
            CanRequestPayout = canPay && openPayout == null && balance.Available > 0 && balance.Available >= program.MinimumPayout
        };
    }

    private async Task<AffiliateTierStatus> TierStatus(long affiliateId)
    {
        var tiers = await _tiers.GetTiers();
        if (tiers.Count == 0)
        {
            return null;
        }

        var progress = await _tiers.GetProgress(affiliateId);
        return new AffiliateTierStatus(AffiliateTierInfo.From(progress.Current), AffiliateTierInfo.From(progress.Next), progress.Sales,
            progress.Remaining, progress.PeriodDays, progress.IsLocked, [.. tiers.Select(AffiliateTierInfo.From)]);
    }

    private AffiliateProfile ToProfile(Affiliate affiliate) => new()
    {
        Id = affiliate.Id,
        Status = affiliate.Status,
        StatusReason = affiliate.StatusReason,
        FullName = affiliate.Address?.ContactName,
        Email = affiliate.Email,
        Phone = affiliate.Address?.Phone,
        CountryId = affiliate.Address?.CountryId,
        StateOrProvinceId = affiliate.Address?.StateOrProvinceId ?? 0,
        FriendlyUrlName = affiliate.FriendlyUrlName,
        Channels = affiliate.Channels,
        PayoutBankName = affiliate.PayoutBankName,
        PayoutAccountNumber = affiliate.PayoutAccountNumber,
        PayoutAccountHolder = affiliate.PayoutAccountHolder,
        CommissionRate = _commissions.Settings.RateFor(affiliate.CommissionRate, affiliate.Tier?.Rate),
        CreatedOn = affiliate.CreatedOn,
        ApprovedOn = affiliate.ApprovedOn,
        LinkParameter = affiliate.FriendlyUrlName != null ? AffiliateLink.NameParameter : AffiliateLink.IdParameter,
        LinkValue = affiliate.FriendlyUrlName ?? affiliate.Id.ToString()
    };

    public async Task<Result> Apply(long userId, AffiliateApplicationForm form)
    {
        var settings = _commissions.Settings;
        if (!settings.Enabled)
        {
            return Result.Fail(AffiliateErrors.ProgramClosed);
        }

        var user = await _userRepository.Query().FirstOrDefaultAsync(x => x.Id == userId && !x.IsDeleted && x.Roles.Any(r => r.RoleId != GuestRoleId));
        if (user == null)
        {
            return Result.Fail(AffiliateErrors.AccountRequired);
        }

        var affiliate = await FindOwn(userId);
        if (affiliate != null && affiliate.Status != AffiliateStatus.Rejected)
        {
            return Result.Fail(AffiliateErrors.AlreadyApplied);
        }

        form ??= new AffiliateApplicationForm();
        if (string.IsNullOrWhiteSpace(form.FullName))
        {
            return Result.Fail(AffiliateErrors.NameRequired);
        }

        if (string.IsNullOrWhiteSpace(form.Phone))
        {
            return Result.Fail(AffiliateErrors.PhoneRequired);
        }

        if (string.IsNullOrWhiteSpace(form.CountryId) || form.StateOrProvinceId is not > 0
            || !await _stateRepository.Query().AnyAsync(x => x.Id == form.StateOrProvinceId && x.CountryId == form.CountryId))
        {
            return Result.Fail(AffiliateErrors.ProvinceRequired);
        }

        if (!string.IsNullOrWhiteSpace(settings.Terms) && !form.AcceptTerms)
        {
            return Result.Fail(AffiliateErrors.TermsRequired);
        }

        var name = await CheckFriendlyName(form.FriendlyUrlName, affiliate?.Id);
        if (!name.Success)
        {
            return name;
        }

        var now = DateTimeOffset.UtcNow;
        if (affiliate == null)
        {
            affiliate = new Affiliate { Address = new Address(), UserId = userId, Email = user.Email };
            _affiliateRepository.Add(affiliate);
        }

        affiliate.Address.ContactName = form.FullName.Trim();
        affiliate.Address.Phone = form.Phone.Trim();
        affiliate.Address.CountryId = form.CountryId;
        affiliate.Address.StateOrProvinceId = form.StateOrProvinceId.Value;
        affiliate.FriendlyUrlName = name.Value;
        affiliate.Channels = Clean(form.Channels, 2000);
        affiliate.PayoutBankName = Clean(form.PayoutBankName, 450);
        affiliate.PayoutAccountNumber = Clean(form.PayoutAccountNumber, 450);
        affiliate.PayoutAccountHolder = Clean(form.PayoutAccountHolder, 450);
        affiliate.TermsAcceptedOn = string.IsNullOrWhiteSpace(settings.Terms) ? null : now;
        affiliate.Status = settings.AutoApprove ? AffiliateStatus.Active : AffiliateStatus.Pending;
        affiliate.ApprovedOn = settings.AutoApprove ? now : null;
        affiliate.StatusReason = null;
        affiliate.LatestUpdatedOn = now;
        await _affiliateRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> UpdateProfile(long userId, AffiliateProfileForm form)
    {
        var affiliate = await FindOwn(userId);
        if (affiliate == null)
        {
            return Result.Fail(AffiliateErrors.NotAffiliate);
        }

        form ??= new AffiliateProfileForm();
        if (string.IsNullOrWhiteSpace(form.Phone))
        {
            return Result.Fail(AffiliateErrors.PhoneRequired);
        }

        var name = await CheckFriendlyName(form.FriendlyUrlName, affiliate.Id);
        if (!name.Success)
        {
            return name;
        }

        affiliate.Address.Phone = form.Phone.Trim();
        affiliate.FriendlyUrlName = name.Value;
        affiliate.Channels = Clean(form.Channels, 2000);
        affiliate.PayoutBankName = Clean(form.PayoutBankName, 450);
        affiliate.PayoutAccountNumber = Clean(form.PayoutAccountNumber, 450);
        affiliate.PayoutAccountHolder = Clean(form.PayoutAccountHolder, 450);
        affiliate.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _affiliateRepository.SaveChangesAsync();
        return Result.Ok();
    }

    /// <summary>The normalized friendly name (null = none) when it is usable.</summary>
    private async Task<Result<string>> CheckFriendlyName(string value, long? affiliateId)
    {
        var name = AffiliateService.NormalizeFriendlyName(value);
        if (name == null && !string.IsNullOrWhiteSpace(value))
        {
            return Result.Fail<string>(AffiliateErrors.LinkNameInvalid);
        }

        if (name != null && await _affiliateRepository.Query().AnyAsync(x => x.FriendlyUrlName == name && x.Id != affiliateId))
        {
            return Result.Fail<string>(AffiliateErrors.LinkNameTaken);
        }

        return Result.Ok(name);
    }

    public async Task<AffiliateDashboard> GetDashboard(long userId, int days)
    {
        var affiliateId = await _affiliateRepository.Query().Where(x => x.UserId == userId && !x.IsDeleted).Select(x => (long?)x.Id).FirstOrDefaultAsync();
        if (affiliateId == null)
        {
            return null;
        }

        await _commissions.ApproveDue();
        days = Math.Clamp(days, 7, 365);
        var lastDay = StoreTime.Today;
        var firstDay = lastDay.AddDays(1 - days);
        var from = StoreTime.StartOfStoreDay(firstDay);
        var clicks = await _clickRepository.Query()
            .Where(x => x.AffiliateId == affiliateId && x.Day >= firstDay && x.Day <= lastDay)
            .Select(x => new { x.Day, x.Source, x.Clicks })
            .ToListAsync();
        var orders = await _commissionRepository.Query()
            .Where(x => x.AffiliateId == affiliateId && x.Kind == AffiliateCommissionKind.Commission && x.Status != AffiliateCommissionStatus.Canceled
                && x.Order.CreatedOn >= from)
            .Select(x => new { x.Order.CreatedOn, x.BaseAmount, x.Amount })
            .ToListAsync();
        var byDay = orders.GroupBy(x => DateOnly.FromDateTime(x.CreatedOn.ToStoreTime().DateTime)).ToDictionary(g => g.Key);
        var clicksByDay = clicks.GroupBy(x => x.Day).ToDictionary(g => g.Key, g => g.Sum(x => x.Clicks));
        var series = Enumerable.Range(0, days).Select(i =>
        {
            var day = firstDay.AddDays(i);
            var dayOrders = byDay.TryGetValue(day, out var g) ? g.ToList() : [];
            return new AffiliateDayStat(day, clicksByDay.GetValueOrDefault(day), dayOrders.Count, dayOrders.Sum(x => x.Amount));
        }).ToList();
        var totalClicks = clicks.Sum(x => x.Clicks);
        var sources = clicks.GroupBy(x => x.Source).Select(g => new AffiliateSourceStat(g.Key, g.Sum(x => x.Clicks)))
            .OrderByDescending(x => x.Clicks).ToList();
        return new AffiliateDashboard(days, totalClicks, orders.Count,
            totalClicks == 0 ? 0 : Math.Round(orders.Count * 100m / totalClicks, 2),
            orders.Sum(x => x.BaseAmount), orders.Sum(x => x.Amount), series, sources);
    }

    public async Task<AffiliatePage<AffiliateCommissionLine>> GetCommissions(long userId, int page, int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var affiliateId = await _affiliateRepository.Query().Where(x => x.UserId == userId && !x.IsDeleted).Select(x => (long?)x.Id).FirstOrDefaultAsync();
        if (affiliateId == null)
        {
            return new AffiliatePage<AffiliateCommissionLine>([], page, pageSize, 0);
        }

        await _commissions.ApproveDue();
        var query = _commissionRepository.Query().Where(x => x.AffiliateId == affiliateId);
        var total = await query.CountAsync();
        var rows = await query.OrderByDescending(x => x.Order.CreatedOn).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new { x.Id, x.Kind, x.OrderId, x.Order.CreatedOn, x.Order.Customer.FullName, x.BaseAmount, x.Rate, x.Amount, x.Status, x.EligibleOn, x.Note, x.PayoutId })
            .ToListAsync();
        return new AffiliatePage<AffiliateCommissionLine>(
            [.. rows.Select(x => new AffiliateCommissionLine(x.Id, x.Kind, x.OrderId, x.CreatedOn, MaskName(x.FullName), x.BaseAmount, x.Rate, x.Amount, x.Status, x.EligibleOn, x.Note, x.PayoutId))],
            page, pageSize, total);
    }

    public async Task<IList<AffiliatePayoutLine>> GetPayouts(long userId)
    {
        var affiliateId = await _affiliateRepository.Query().Where(x => x.UserId == userId && !x.IsDeleted).Select(x => (long?)x.Id).FirstOrDefaultAsync();
        return affiliateId == null ? [] : await Payouts(affiliateId.Value);
    }

    private async Task<IList<AffiliatePayoutLine>> Payouts(long affiliateId)
    {
        var rows = await _payoutRepository.Query().Where(x => x.AffiliateId == affiliateId)
            .OrderByDescending(x => x.CreatedOn).ThenByDescending(x => x.Id)
            .Select(x => new { x.Id, x.CreatedOn, x.Amount, x.Status, x.BankName, x.AccountNumber, x.TransactionReference, x.Note, x.PaidOn, Count = x.Commissions.Count })
            .ToListAsync();
        return [.. rows.Select(x => new AffiliatePayoutLine(x.Id, x.CreatedOn, x.Amount, x.Status, x.BankName, MaskAccount(x.AccountNumber),
            x.TransactionReference, x.Note, x.PaidOn, x.Count))];
    }

    public async Task<Result<long>> RequestPayout(long userId)
    {
        var affiliateId = await _affiliateRepository.Query().Where(x => x.UserId == userId && !x.IsDeleted).Select(x => (long?)x.Id).FirstOrDefaultAsync();
        return affiliateId == null
            ? Result.Fail<long>(AffiliateErrors.NotAffiliate)
            : await _commissions.CreatePayout(affiliateId.Value, byStore: false);
    }

    public async Task<IList<AffiliateShortLinkLine>> GetShortLinks(long userId)
    {
        var affiliateId = await OwnId(userId);
        if (affiliateId == null)
        {
            return [];
        }

        return await _shortLinkRepository.Query().Where(x => x.AffiliateId == affiliateId)
            .OrderByDescending(x => x.CreatedOn).ThenByDescending(x => x.Id)
            .Select(x => new AffiliateShortLinkLine(x.Id, x.Code, x.Path, x.Name, x.Source, x.Clicks, x.LastClickedOn, x.CreatedOn))
            .ToListAsync();
    }

    public async Task<Result<AffiliateShortLinkLine>> CreateShortLink(long userId, AffiliateShortLinkForm form, string storeHost)
    {
        var affiliate = await _affiliateRepository.Query().AsNoTracking().FirstOrDefaultAsync(x => x.UserId == userId && !x.IsDeleted);
        if (affiliate == null)
        {
            return Result.Fail<AffiliateShortLinkLine>(AffiliateErrors.NotAffiliate);
        }

        if (affiliate.Status != AffiliateStatus.Active)
        {
            return Result.Fail<AffiliateShortLinkLine>(AffiliateErrors.NotActive);
        }

        var path = AffiliateService.NormalizeStorePath(form?.Url, storeHost);
        if (path == null)
        {
            return Result.Fail<AffiliateShortLinkLine>(AffiliateErrors.ShortLinkUrlInvalid);
        }

        if (await _shortLinkRepository.Query().CountAsync(x => x.AffiliateId == affiliate.Id) >= MaxShortLinks)
        {
            return Result.Fail<AffiliateShortLinkLine>(AffiliateErrors.ShortLinkLimit);
        }

        var link = new AffiliateShortLink
        {
            AffiliateId = affiliate.Id,
            Code = await NewShortCode(),
            Path = path,
            Name = Clean(form.Name, 200),
            Source = AffiliateService.NormalizeSource(form.Source)
        };
        _shortLinkRepository.Add(link);
        await _shortLinkRepository.SaveChangesAsync();
        return Result.Ok(new AffiliateShortLinkLine(link.Id, link.Code, link.Path, link.Name, link.Source, 0, null, link.CreatedOn));
    }

    public async Task<Result> DeleteShortLink(long userId, long id)
    {
        var affiliateId = await OwnId(userId);
        var link = affiliateId == null ? null : await _shortLinkRepository.Query().FirstOrDefaultAsync(x => x.Id == id && x.AffiliateId == affiliateId);
        if (link == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        _shortLinkRepository.Remove(link);
        await _shortLinkRepository.SaveChangesAsync();
        return Result.Ok();
    }

    private Task<long?> OwnId(long userId) =>
        _affiliateRepository.Query().Where(x => x.UserId == userId && !x.IsDeleted).Select(x => (long?)x.Id).FirstOrDefaultAsync();

    /// <summary>7 characters without look-alikes (no 0/o, 1/l/i), unused.</summary>
    private async Task<string> NewShortCode()
    {
        while (true)
        {
            var code = new string([.. Enumerable.Range(0, 7).Select(_ => ShortCodeAlphabet[RandomNumberGenerator.GetInt32(ShortCodeAlphabet.Length)])]);
            if (!await _shortLinkRepository.Query().AnyAsync(x => x.Code == code))
            {
                return code;
            }
        }
    }

    public string Describe(string error) => error switch
    {
        AffiliateErrors.ShortLinkUrlInvalid => _localizer["Paste the address of a page of our store."],
        AffiliateErrors.ShortLinkLimit => _localizer["You have too many short links, delete some first."],
        AffiliateErrors.ProgramClosed => _localizer["The affiliate program is not open at the moment."],
        AffiliateErrors.AccountRequired => _localizer["Sign in with a registered account to join the affiliate program."],
        AffiliateErrors.AlreadyApplied => _localizer["You have already applied to the affiliate program."],
        AffiliateErrors.NotAffiliate => _localizer["You are not an affiliate yet."],
        AffiliateErrors.NotActive => _localizer["Your affiliate account is not active."],
        AffiliateErrors.NameRequired => _localizer["Enter your full name."],
        AffiliateErrors.PhoneRequired => _localizer["Enter your phone number."],
        AffiliateErrors.ProvinceRequired => _localizer["Choose your country and state / province."],
        AffiliateErrors.LinkNameInvalid => _localizer["The link name needs letters or digits."],
        AffiliateErrors.LinkNameTaken => _localizer["This link name is already taken, choose another one."],
        AffiliateErrors.TermsRequired => _localizer["Accept the affiliate program terms to apply."],
        AffiliateErrors.PayoutInfoRequired => _localizer["Enter your bank, account number and account holder first."],
        AffiliateErrors.PayoutOpen => _localizer["You already have a payout being processed."],
        AffiliateErrors.PayoutBelowMinimum => _localizer["Your available commissions are below the minimum payout."],
        AffiliateErrors.NothingToPay => _localizer["You have no approved commissions to pay out."],
        ResultErrors.NotFound => _localizer["You are not an affiliate yet."],
        _ => error
    };

    private static string Clean(string value, int length)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = value.Trim();
        return text.Length > length ? text[..length] : text;
    }
}
