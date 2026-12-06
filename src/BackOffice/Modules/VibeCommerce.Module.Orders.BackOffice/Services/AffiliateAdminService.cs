using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.BackOffice.ViewModels;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;

namespace VibeCommerce.Module.Orders.BackOffice.Services;

/// <summary>Promotions &gt; Affiliates (admins only): partners, their links, the customers and orders they brought.</summary>
public interface IAffiliateAdminService
{
    Task<SmartTableResult<AffiliateGridItem>> GetGrid(SmartTableParam param);

    Task<Result<AffiliateDetail>> Get(long id);

    Task<Result<long>> Create(AffiliateForm form);

    Task<Result> Update(long id, AffiliateForm form);

    /// <summary>Hides the affiliate (customers and orders keep pointing at it) and frees its friendly name.</summary>
    Task<Result> Delete(long id);

    /// <summary>Affiliates not deleted, for pickers (customer form).</summary>
    Task<IList<AffiliateOption>> GetOptions();

    Task<Result<SmartTableResult<AffiliateCustomerItem>>> GetCustomers(long id, SmartTableParam param);

    Task<Result<SmartTableResult<AffiliateOrderItem>>> GetOrders(long id, SmartTableParam param);

    /// <summary>Activates a pending (or refused/suspended) affiliate and emails it when it applied from the storefront.</summary>
    Task<Result> Approve(long id);

    /// <summary>Refuses a pending application (reason shown to the applicant) and emails it.</summary>
    Task<Result> Reject(long id, string reason);

    AffiliateSettings GetSettings();

    Task<Result> SaveSettings(AffiliateSettings settings);

    Task<AffiliateAdminDashboard> GetDashboard(int days);

    Task<Result<IList<AffiliateShortLinkItem>>> GetShortLinks(long id);

    Task<Result> DeleteShortLink(long id, long linkId);
}

public class AffiliateAdminService(
    IRepository<Affiliate> affiliateRepository,
    IRepository<User> userRepository,
    IRepository<Order> orderRepository,
    IRepository<StateOrProvince> stateRepository,
    IRepository<AffiliateCommission> commissionRepository,
    IRepository<AffiliatePayout> payoutRepository,
    IRepository<AffiliateClickStat> clickRepository,
    IRepositoryWithTypedId<AppSetting, string> appSettingRepository,
    IRepository<AffiliateTier> tierRepository,
    IRepository<AffiliateShortLink> shortLinkRepository,
    IAffiliateCommissionService commissions,
    IAffiliateTierService tiers,
    IAffiliateRateResolver rates,
    ILocationValidator locations,
    IAffiliateEmailService emails,
    IConfiguration configuration) : IAffiliateAdminService
{
    private static readonly AffiliatePayoutStatus[] OpenPayoutStatuses = [AffiliatePayoutStatus.Requested, AffiliatePayoutStatus.Processing];

    private const long GuestRoleId = 3;

    /// <summary>Orders that brought no money: canceled, refunded, payment failed.</summary>
    private static readonly OrderStatus[] Lost = [OrderStatus.Canceled, OrderStatus.Refunded, OrderStatus.PaymentFailed];

    private readonly IRepository<Affiliate> _affiliateRepository = affiliateRepository;
    private readonly IRepository<User> _userRepository = userRepository;
    private readonly IRepository<Order> _orderRepository = orderRepository;
    private readonly IRepository<StateOrProvince> _stateRepository = stateRepository;
    private readonly IRepository<AffiliateCommission> _commissionRepository = commissionRepository;
    private readonly IRepository<AffiliatePayout> _payoutRepository = payoutRepository;
    private readonly IRepository<AffiliateClickStat> _clickRepository = clickRepository;
    private readonly IRepositoryWithTypedId<AppSetting, string> _appSettingRepository = appSettingRepository;
    private readonly IRepository<AffiliateTier> _tierRepository = tierRepository;
    private readonly IRepository<AffiliateShortLink> _shortLinkRepository = shortLinkRepository;
    private readonly IAffiliateCommissionService _commissions = commissions;
    private readonly IAffiliateTierService _tiers = tiers;
    private readonly IAffiliateRateResolver _rates = rates;
    private readonly ILocationValidator _locations = locations;
    private readonly IAffiliateEmailService _emails = emails;
    private readonly IConfiguration _configuration = configuration;

    /// <summary>Registered (not guest-only) customers referred by the affiliate.</summary>
    private IQueryable<User> Customers(IQueryable<User> users) =>
        users.Where(x => x.AccountType == AccountType.Customer && !x.IsDeleted && !(x.Roles.Count == 1 && x.Roles.Any(r => r.RoleId == GuestRoleId)));

    private IQueryable<Order> AffiliatedOrders(long affiliateId) =>
        _orderRepository.Query().Where(x => x.AffiliateId == affiliateId && x.ParentId == null);

    public Task<SmartTableResult<AffiliateGridItem>> GetGrid(SmartTableParam param)
    {
        var filter = param.ReadFilter<AffiliateGridFilter>();
        var query = _affiliateRepository.Query().Where(x => !x.IsDeleted);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().TrimStart('#');
            var number = long.TryParse(term, out var n) ? n : -1;
            var byText = query.WhereContainsTextInAny(term, x => x.Address.ContactName, x => x.Email, x => x.Address.Phone, x => x.Company, x => x.FriendlyUrlName)
                .Select(x => x.Id);
            query = query.Where(x => x.Id == number || byText.Contains(x.Id));
        }

        if (filter.Statuses.Count > 0)
        {
            var statuses = filter.Statuses.Select(x => (AffiliateStatus)x).ToList();
            query = query.Where(x => statuses.Contains(x.Status));
        }

        query = query.WhereInDateRange(x => x.CreatedOn, filter.Created);
        var users = Customers(_userRepository.Query());
        var orders = _orderRepository.Query().Where(x => x.ParentId == null);
        var earned = _commissionRepository.Query().Where(c => c.Status == AffiliateCommissionStatus.Approved || c.Status == AffiliateCommissionStatus.Paid);
        return Task.FromResult(query.ToSmartTableResult(param, x => new AffiliateGridItem
        {
            Id = x.Id,
            Name = x.Address.ContactName,
            Email = x.Email,
            Phone = x.Address.Phone,
            Company = x.Company,
            FriendlyUrlName = x.FriendlyUrlName,
            Status = (int)x.Status,
            UserId = x.UserId,
            CommissionRate = x.CommissionRate,
            TierId = x.TierId,
            TierName = x.Tier.Name,
            CustomerCount = users.Count(u => u.AffiliateId == x.Id),
            OrderCount = orders.Count(o => o.AffiliateId == x.Id),
            EarnedCommission = earned.Where(c => c.AffiliateId == x.Id).Sum(c => (decimal?)c.Amount) ?? 0,
            CreatedOn = x.CreatedOn
        }));
    }

    public async Task<Result<AffiliateDetail>> Get(long id)
    {
        if (!await _affiliateRepository.Query().AnyAsync(x => x.Id == id && !x.IsDeleted))
        {
            return Result.Fail<AffiliateDetail>(ResultErrors.NotFound);
        }

        var balance = await _commissions.GetBalance(id);
        await _tiers.Refresh(id);
        var affiliate = await _affiliateRepository.Query().Include(x => x.Address).Include(x => x.User).Include(x => x.Tier).AsNoTracking()
            .FirstAsync(x => x.Id == id);
        var progress = await _tiers.GetProgress(id);
        var baseRate = _rates.BaseRate(affiliate, _commissions.Settings);

        var orderTotals = await AffiliatedOrders(id)
            .GroupBy(x => Lost.Contains(x.OrderStatus))
            .Select(g => new { Lost = g.Key, Count = g.Count(), Total = g.Sum(x => x.OrderTotal) })
            .ToListAsync();
        var kept = orderTotals.FirstOrDefault(x => !x.Lost);
        var address = affiliate.Address;
        var baseUrl = (_configuration["FrontStore:BaseUrl"] ?? "").TrimEnd('/');
        return Result.Ok(new AffiliateDetail
        {
            Id = affiliate.Id,
            Status = (int)affiliate.Status,
            StatusReason = affiliate.StatusReason,
            UserId = affiliate.UserId,
            UserName = affiliate.User?.FullName,
            UserEmail = affiliate.User?.Email,
            CommissionRate = affiliate.CommissionRate,
            EffectiveCommissionRate = baseRate.Rate,
            RateSource = (int)baseRate.Source,
            TierId = affiliate.TierId,
            IsTierLocked = affiliate.IsTierLocked,
            TierName = affiliate.Tier?.Name,
            TierSales = progress?.Sales ?? 0,
            NextTierName = progress?.Next?.Name,
            NextTierRemaining = progress?.Remaining,
            Channels = affiliate.Channels,
            PayoutBankName = affiliate.PayoutBankName,
            PayoutAccountNumber = affiliate.PayoutAccountNumber,
            PayoutAccountHolder = affiliate.PayoutAccountHolder,
            ApprovedOn = affiliate.ApprovedOn,
            TermsAcceptedOn = affiliate.TermsAcceptedOn,
            ContactName = address.ContactName,
            Email = affiliate.Email,
            Phone = address.Phone,
            Company = affiliate.Company,
            AddressLine1 = address.AddressLine1,
            AddressLine2 = address.AddressLine2,
            CountryId = address.CountryId,
            StateOrProvinceId = address.StateOrProvinceId,
            DistrictId = address.DistrictId,
            City = address.City,
            ZipCode = address.ZipCode,
            FriendlyUrlName = affiliate.FriendlyUrlName,
            AdminComment = affiliate.AdminComment,
            CreatedOn = affiliate.CreatedOn,
            LatestUpdatedOn = affiliate.LatestUpdatedOn,
            Url = $"{baseUrl}/?{AffiliateLink.IdParameter}={affiliate.Id}",
            FriendlyUrl = affiliate.FriendlyUrlName == null ? null : $"{baseUrl}/?{AffiliateLink.NameParameter}={affiliate.FriendlyUrlName}",
            Stats = new AffiliateStats
            {
                Clicks = await _clickRepository.Query().Where(x => x.AffiliateId == id).SumAsync(x => (int?)x.Clicks) ?? 0,
                PendingCommission = balance.Pending,
                AvailableCommission = balance.Available,
                InPayoutCommission = balance.InPayout,
                PaidCommission = balance.Paid,
                CustomerCount = await Customers(_userRepository.Query()).CountAsync(x => x.AffiliateId == id),
                GuestCount = await _userRepository.Query().CountAsync(x => x.AffiliateId == id && x.Roles.Count == 1 && x.Roles.Any(r => r.RoleId == GuestRoleId)),
                OrderCount = orderTotals.Sum(x => x.Count),
                OrderTotal = kept?.Total ?? 0,
                LostOrderCount = orderTotals.FirstOrDefault(x => x.Lost)?.Count ?? 0
            }
        });
    }

    public async Task<Result<long>> Create(AffiliateForm form)
    {
        var validation = await Validate(form, null);
        if (!validation.Success)
        {
            return Result.Fail<long>(validation.Error);
        }


        var affiliate = new Affiliate { Address = new Address() };
        Apply(affiliate, form, validation.Value);
        if (affiliate.Status == AffiliateStatus.Active)
        {
            affiliate.ApprovedOn = DateTimeOffset.UtcNow;
        }

        _affiliateRepository.Add(affiliate);
        await _affiliateRepository.SaveChangesAsync();
        await _tiers.Refresh(affiliate.Id);
        return Result.Ok(affiliate.Id);
    }

    public async Task<Result> Update(long id, AffiliateForm form)
    {
        var affiliate = await _affiliateRepository.Query().Include(x => x.Address).FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (affiliate == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        var validation = await Validate(form, id);
        if (!validation.Success)
        {
            return validation;
        }

        Apply(affiliate, form, validation.Value);
        if (affiliate.Status == AffiliateStatus.Active && affiliate.ApprovedOn == null)
        {
            affiliate.ApprovedOn = DateTimeOffset.UtcNow;
        }

        affiliate.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _affiliateRepository.SaveChangesAsync();
        await _tiers.Refresh(id);
        return Result.Ok();
    }

    public async Task<Result> Delete(long id)
    {
        var affiliate = await _affiliateRepository.Query().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (affiliate == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (await _payoutRepository.Query().AnyAsync(x => x.AffiliateId == id && OpenPayoutStatuses.Contains(x.Status)))
        {
            return Result.Fail("Cộng tác viên còn yêu cầu chi trả chưa xử lý: hãy chi trả hoặc từ chối nó trước.");
        }

        // The account and the friendly name are free again (the customer may apply again).
        affiliate.IsDeleted = true;
        affiliate.FriendlyUrlName = null;
        affiliate.UserId = null;
        affiliate.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _affiliateRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<IList<AffiliateOption>> GetOptions() =>
        await _affiliateRepository.Query()
            .Where(x => !x.IsDeleted)
            .OrderBy(x => x.Address.ContactName)
            .Select(x => new AffiliateOption(x.Id, x.Address.ContactName, (int)x.Status))
            .ToListAsync();

    public async Task<Result<SmartTableResult<AffiliateCustomerItem>>> GetCustomers(long id, SmartTableParam param)
    {
        if (!await _affiliateRepository.Query().AnyAsync(x => x.Id == id && !x.IsDeleted))
        {
            return Result.Fail<SmartTableResult<AffiliateCustomerItem>>(ResultErrors.NotFound);
        }

        var orders = AffiliatedOrders(id);
        var query = Customers(_userRepository.Query()).Where(x => x.AffiliateId == id);
        return Result.Ok(query.ToSmartTableResult(param, x => new AffiliateCustomerItem
        {
            Id = x.Id,
            FullName = x.FullName,
            Email = x.Email,
            OrderCount = orders.Count(o => o.CustomerId == x.Id),
            AffiliateAssignedOn = x.AffiliateAssignedOn,
            CreatedOn = x.CreatedOn
        }));
    }

    public async Task<Result<SmartTableResult<AffiliateOrderItem>>> GetOrders(long id, SmartTableParam param)
    {
        if (!await _affiliateRepository.Query().AnyAsync(x => x.Id == id && !x.IsDeleted))
        {
            return Result.Fail<SmartTableResult<AffiliateOrderItem>>(ResultErrors.NotFound);
        }

        var filter = param.ReadFilter<AffiliateOrderGridFilter>();
        var query = AffiliatedOrders(id);
        if (filter.Statuses.Count > 0)
        {
            var statuses = filter.Statuses.Select(x => (OrderStatus)x).ToList();
            query = query.Where(x => statuses.Contains(x.OrderStatus));
        }

        query = query.WhereInDateRange(x => x.CreatedOn, filter.Created);
        var commissions = _commissionRepository.Query();
        return Result.Ok(query.ToSmartTableResult(param, x => new AffiliateOrderItem
        {
            Id = x.Id,
            CreatedOn = x.CreatedOn,
            CustomerId = x.CustomerId,
            CustomerName = x.Customer.FullName,
            OrderStatus = x.OrderStatus.ToString(),
            OrderTotal = x.OrderTotal,
            CommissionAmount = commissions.Where(c => c.OrderId == x.Id && c.Kind == AffiliateCommissionKind.Commission).Select(c => (decimal?)c.Amount).FirstOrDefault(),
            CommissionStatus = commissions.Where(c => c.OrderId == x.Id && c.Kind == AffiliateCommissionKind.Commission).Select(c => (int?)c.Status).FirstOrDefault(),
            AdjustmentAmount = commissions.Where(c => c.OrderId == x.Id && c.Kind == AffiliateCommissionKind.Adjustment && c.Status != AffiliateCommissionStatus.Canceled)
                .Sum(c => (decimal?)c.Amount)
        }));
    }

    /// <summary>Checks the form; the value is the normalized friendly name (null = none) and the account to link.</summary>
    private async Task<Result<(string FriendlyName, long? UserId)>> Validate(AffiliateForm form, long? id)
    {
        static Result<(string, long?)> Fail(string message) => Result.Fail<(string, long?)>(message);

        if (form == null)
        {
            return Fail("Thiếu dữ liệu cộng tác viên.");
        }

        if (!Enum.IsDefined(typeof(AffiliateStatus), form.Status))
        {
            return Fail("Trạng thái không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(form.ContactName))
        {
            return Fail("Nhập tên cộng tác viên.");
        }

        if (!string.IsNullOrWhiteSpace(form.Email) && !MailAddress.TryCreate(form.Email.Trim(), out _))
        {
            return Fail("Email không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(form.CountryId) || form.StateOrProvinceId is not > 0
            || !await _stateRepository.Query().AnyAsync(x => x.Id == form.StateOrProvinceId && x.CountryId == form.CountryId))
        {
            return Fail("Chọn quốc gia và tỉnh / thành.");
        }

        if (form.DistrictId is > 0 && await _locations.Check(form.CountryId, form.StateOrProvinceId.Value, form.DistrictId, shipping: false) != null)
        {
            return Fail("Phường / xã không thuộc tỉnh / thành đã chọn.");
        }

        if (form.CommissionRate is < 0 or > 100)
        {
            return Fail("Tỷ lệ hoa hồng phải từ 0 đến 100%.");
        }

        if (form.IsTierLocked && form.TierId != null && !await _tierRepository.Query().AnyAsync(x => x.Id == form.TierId))
        {
            return Fail("Hạng đã chọn không còn.");
        }

        var friendlyName = AffiliateService.NormalizeFriendlyName(form.FriendlyUrlName);
        if (friendlyName == null && !string.IsNullOrWhiteSpace(form.FriendlyUrlName))
        {
            return Fail("Tên trong liên kết cần có chữ hoặc số.");
        }

        if (friendlyName != null && await _affiliateRepository.Query().AnyAsync(x => x.FriendlyUrlName == friendlyName && x.Id != id))
        {
            return Fail($"Tên trong liên kết “{friendlyName}” đã được cộng tác viên khác dùng.");
        }

        long? userId = null;
        if (!string.IsNullOrWhiteSpace(form.UserEmail))
        {
            var email = form.UserEmail.Trim().ToUpperInvariant();
            userId = await Customers(_userRepository.Query()).Where(x => x.NormalizedEmail == email).Select(x => (long?)x.Id).FirstOrDefaultAsync();
            if (userId == null)
            {
                return Fail($"Không có tài khoản khách hàng nào với email “{form.UserEmail.Trim()}”.");
            }

            if (await _affiliateRepository.Query().AnyAsync(x => x.UserId == userId && x.Id != id && !x.IsDeleted))
            {
                return Fail("Tài khoản này đã là một cộng tác viên khác.");
            }
        }

        return Result.Ok<(string, long?)>((friendlyName, userId));
    }

    private void Apply(Affiliate affiliate, AffiliateForm form, (string FriendlyName, long? UserId) checkedValues)
    {
        static string Clean(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        affiliate.Status = (AffiliateStatus)form.Status;
        affiliate.StatusReason = affiliate.Status is AffiliateStatus.Rejected or AffiliateStatus.Suspended ? Clean(form.StatusReason) : null;
        affiliate.Email = Clean(form.Email);
        affiliate.Company = Clean(form.Company);
        affiliate.FriendlyUrlName = checkedValues.FriendlyName;
        affiliate.UserId = checkedValues.UserId;
        affiliate.AdminComment = HtmlContent.SanitizeOrNull(form.AdminComment);
        affiliate.CommissionRate = form.CommissionRate.HasValue ? Math.Round(form.CommissionRate.Value, 2) : null;
        affiliate.IsTierLocked = form.IsTierLocked;
        if (form.IsTierLocked)
        {
            affiliate.TierId = form.TierId;
        }
        affiliate.Channels = Clean(form.Channels);
        affiliate.PayoutBankName = Clean(form.PayoutBankName);
        affiliate.PayoutAccountNumber = Clean(form.PayoutAccountNumber);
        affiliate.PayoutAccountHolder = Clean(form.PayoutAccountHolder);
        var address = affiliate.Address;
        address.ContactName = form.ContactName.Trim();
        address.Phone = Clean(form.Phone);
        address.AddressLine1 = Clean(form.AddressLine1);
        address.AddressLine2 = Clean(form.AddressLine2);
        address.CountryId = form.CountryId;
        address.StateOrProvinceId = form.StateOrProvinceId.Value;
        address.DistrictId = form.DistrictId is > 0 ? form.DistrictId : null;
        address.City = Clean(form.City);
        address.ZipCode = Clean(form.ZipCode);
    }

    public async Task<Result> Approve(long id)
    {
        var affiliate = await _affiliateRepository.Query().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (affiliate == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (affiliate.Status == AffiliateStatus.Active)
        {
            return Result.Fail("Cộng tác viên đã đang hoạt động.");
        }

        var wasApplication = affiliate.Status == AffiliateStatus.Pending;
        affiliate.Status = AffiliateStatus.Active;
        affiliate.StatusReason = null;
        affiliate.ApprovedOn ??= DateTimeOffset.UtcNow;
        affiliate.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _affiliateRepository.SaveChangesAsync();
        if (wasApplication && affiliate.UserId != null)
        {
            await _emails.ApplicationApproved(affiliate);
        }

        return Result.Ok();
    }

    public async Task<Result> Reject(long id, string reason)
    {
        var affiliate = await _affiliateRepository.Query().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (affiliate == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (affiliate.Status != AffiliateStatus.Pending)
        {
            return Result.Fail("Chỉ từ chối được đơn đăng ký đang chờ duyệt; muốn dừng cộng tác viên thì chuyển sang “Tạm dừng”.");
        }

        affiliate.Status = AffiliateStatus.Rejected;
        affiliate.StatusReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        affiliate.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _affiliateRepository.SaveChangesAsync();
        if (affiliate.UserId != null)
        {
            await _emails.ApplicationRejected(affiliate);
        }

        return Result.Ok();
    }

    public AffiliateSettings GetSettings() => _commissions.Settings;

    public async Task<Result> SaveSettings(AffiliateSettings settings)
    {
        if (settings == null)
        {
            return Result.Fail("Thiếu dữ liệu cài đặt.");
        }

        if (settings.DefaultCommissionRate is < 0 or > 100)
        {
            return Result.Fail("Tỷ lệ hoa hồng mặc định phải từ 0 đến 100%.");
        }

        if (settings.AttributionDays < 0 || settings.HoldDays < 0 || settings.MinimumPayout < 0 || settings.TierPeriodDays < 0)
        {
            return Result.Fail("Các giá trị không được âm.");
        }

        settings.Terms = HtmlContent.SanitizeOrNull(settings.Terms) ?? "";
        var existing = await _appSettingRepository.Query().Where(x => x.Id.StartsWith(AffiliateSettings.Prefix)).ToDictionaryAsync(x => x.Id);
        foreach (var (key, value) in settings.ToAppSettings())
        {
            if (existing.TryGetValue(key, out var row))
            {
                row.Value = value;
            }
            else
            {
                _appSettingRepository.Add(new AppSetting(key) { Module = "Core", IsVisibleInCommonSettingPage = false, Value = value });
            }
        }

        await _appSettingRepository.SaveChangesAsync();
        ((IConfigurationRoot)_configuration).Reload();
        await _tiers.RefreshAll();
        return Result.Ok();
    }

    public async Task<AffiliateAdminDashboard> GetDashboard(int days)
    {
        await _commissions.ApproveDue();
        days = Math.Clamp(days, 7, 365);
        var lastDay = StoreTime.Today;
        var firstDay = lastDay.AddDays(1 - days);
        var previousFirstDay = firstDay.AddDays(-days);
        var from = StoreTime.StartOfStoreDay(previousFirstDay);
        var currentFrom = StoreTime.StartOfStoreDay(firstDay);

        var clicks = await _clickRepository.Query()
            .Where(x => x.Day >= previousFirstDay && x.Day <= lastDay)
            .Select(x => new { x.Day, x.Source, x.Clicks })
            .ToListAsync();
        var orders = await _commissionRepository.Query()
            .Where(x => x.Kind == AffiliateCommissionKind.Commission && x.Status != AffiliateCommissionStatus.Canceled && x.Order.CreatedOn >= from)
            .Select(x => new { x.AffiliateId, Name = x.Affiliate.Address.ContactName, x.Order.CreatedOn, x.BaseAmount, x.Amount })
            .ToListAsync();

        static AffiliatePeriodKpis Kpis(int clickCount, IReadOnlyCollection<decimal> sales, decimal commission) =>
            new(clickCount, sales.Count, sales.Sum(), commission, clickCount == 0 ? 0 : Math.Round(sales.Count * 100m / clickCount, 2));

        var currentOrders = orders.Where(x => x.CreatedOn >= currentFrom).ToList();
        var previousOrders = orders.Where(x => x.CreatedOn < currentFrom).ToList();
        var currentClicks = clicks.Where(x => x.Day >= firstDay).ToList();
        var byDay = currentOrders.GroupBy(x => DateOnly.FromDateTime(x.CreatedOn.ToStoreTime().DateTime)).ToDictionary(g => g.Key);
        var clicksByDay = currentClicks.GroupBy(x => x.Day).ToDictionary(g => g.Key, g => g.Sum(x => x.Clicks));

        var commissionSums = await _commissionRepository.Query()
            .Where(x => x.Status != AffiliateCommissionStatus.Canceled)
            .GroupBy(x => new { x.Status, Reserved = x.PayoutId != null })
            .Select(g => new { g.Key.Status, g.Key.Reserved, Amount = g.Sum(x => x.Amount) })
            .ToListAsync();
        var openPayouts = await _payoutRepository.Query().Where(x => OpenPayoutStatuses.Contains(x.Status))
            .GroupBy(x => 1).Select(g => new { Count = g.Count(), Amount = g.Sum(x => x.Amount) }).FirstOrDefaultAsync();

        return new AffiliateAdminDashboard
        {
            Days = days,
            Current = Kpis(currentClicks.Sum(x => x.Clicks), [.. currentOrders.Select(x => x.BaseAmount)], currentOrders.Sum(x => x.Amount)),
            Previous = Kpis(clicks.Where(x => x.Day < firstDay).Sum(x => x.Clicks), [.. previousOrders.Select(x => x.BaseAmount)], previousOrders.Sum(x => x.Amount)),
            Series = [.. Enumerable.Range(0, days).Select(i =>
            {
                var day = firstDay.AddDays(i);
                var dayOrders = byDay.TryGetValue(day, out var g) ? g.ToList() : [];
                return new AffiliateAdminDayStat(day, clicksByDay.GetValueOrDefault(day), dayOrders.Count, dayOrders.Sum(x => x.BaseAmount), dayOrders.Sum(x => x.Amount));
            })],
            Top = [.. currentOrders.GroupBy(x => new { x.AffiliateId, x.Name })
                .Select(g => new AffiliateTopItem(g.Key.AffiliateId, g.Key.Name, g.Count(), g.Sum(x => x.BaseAmount), g.Sum(x => x.Amount)))
                .OrderByDescending(x => x.Commission).ThenByDescending(x => x.Sales).Take(5)],
            Sources = [.. currentClicks.GroupBy(x => x.Source).Select(g => new AffiliateSourceItem(g.Key, g.Sum(x => x.Clicks))).OrderByDescending(x => x.Clicks)],
            PendingCommission = commissionSums.Where(x => x.Status == AffiliateCommissionStatus.Pending).Sum(x => x.Amount),
            AvailableCommission = commissionSums.Where(x => x.Status == AffiliateCommissionStatus.Approved && !x.Reserved).Sum(x => x.Amount),
            InPayoutCommission = commissionSums.Where(x => x.Status == AffiliateCommissionStatus.Approved && x.Reserved).Sum(x => x.Amount),
            PaidCommission = commissionSums.Where(x => x.Status == AffiliateCommissionStatus.Paid).Sum(x => x.Amount),
            ActiveAffiliates = await _affiliateRepository.Query().CountAsync(x => !x.IsDeleted && x.Status == AffiliateStatus.Active),
            PendingApplications = await _affiliateRepository.Query().CountAsync(x => !x.IsDeleted && x.Status == AffiliateStatus.Pending),
            OpenPayouts = openPayouts?.Count ?? 0,
            OpenPayoutAmount = openPayouts?.Amount ?? 0
        };
    }

    public async Task<Result<IList<AffiliateShortLinkItem>>> GetShortLinks(long id)
    {
        if (!await _affiliateRepository.Query().AnyAsync(x => x.Id == id && !x.IsDeleted))
        {
            return Result.Fail<IList<AffiliateShortLinkItem>>(ResultErrors.NotFound);
        }

        var baseUrl = (_configuration["FrontStore:BaseUrl"] ?? "").TrimEnd('/');
        var links = await _shortLinkRepository.Query().Where(x => x.AffiliateId == id)
            .OrderByDescending(x => x.CreatedOn).ThenByDescending(x => x.Id)
            .Select(x => new { x.Id, x.Code, x.Path, x.Name, x.Source, x.Clicks, x.LastClickedOn, x.CreatedOn })
            .ToListAsync();
        return Result.Ok<IList<AffiliateShortLinkItem>>([.. links.Select(x => new AffiliateShortLinkItem(x.Id, x.Code, $"{baseUrl}/go/{x.Code}",
            x.Path, x.Name, x.Source, x.Clicks, x.LastClickedOn, x.CreatedOn))]);
    }

    public async Task<Result> DeleteShortLink(long id, long linkId)
    {
        var link = await _shortLinkRepository.Query().FirstOrDefaultAsync(x => x.Id == linkId && x.AffiliateId == id);
        if (link == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        _shortLinkRepository.Remove(link);
        await _shortLinkRepository.SaveChangesAsync();
        return Result.Ok();
    }
}
