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
}

public class AffiliateAdminService(
    IRepository<Affiliate> affiliateRepository,
    IRepository<User> userRepository,
    IRepository<Order> orderRepository,
    IRepository<StateOrProvince> stateRepository,
    IConfiguration configuration) : IAffiliateAdminService
{
    private const long GuestRoleId = 3;

    /// <summary>Orders that brought no money: canceled, refunded, payment failed.</summary>
    private static readonly OrderStatus[] Lost = [OrderStatus.Canceled, OrderStatus.Refunded, OrderStatus.PaymentFailed];

    private readonly IRepository<Affiliate> _affiliateRepository = affiliateRepository;
    private readonly IRepository<User> _userRepository = userRepository;
    private readonly IRepository<Order> _orderRepository = orderRepository;
    private readonly IRepository<StateOrProvince> _stateRepository = stateRepository;
    private readonly IConfiguration _configuration = configuration;

    /// <summary>Registered (not guest-only) customers referred by the affiliate.</summary>
    private IQueryable<User> Customers(IQueryable<User> users) =>
        users.Where(x => !x.IsDeleted && !(x.Roles.Count == 1 && x.Roles.Any(r => r.RoleId == GuestRoleId)));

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
            var active = filter.Statuses.Contains("active");
            var inactive = filter.Statuses.Contains("inactive");
            query = query.Where(x => (active && x.IsActive) || (inactive && !x.IsActive));
        }

        query = query.WhereInDateRange(x => x.CreatedOn, filter.Created);
        var users = Customers(_userRepository.Query());
        var orders = _orderRepository.Query().Where(x => x.ParentId == null);
        return Task.FromResult(query.ToSmartTableResult(param, x => new AffiliateGridItem
        {
            Id = x.Id,
            Name = x.Address.ContactName,
            Email = x.Email,
            Phone = x.Address.Phone,
            Company = x.Company,
            FriendlyUrlName = x.FriendlyUrlName,
            IsActive = x.IsActive,
            CustomerCount = users.Count(u => u.AffiliateId == x.Id),
            OrderCount = orders.Count(o => o.AffiliateId == x.Id),
            CreatedOn = x.CreatedOn
        }));
    }

    public async Task<Result<AffiliateDetail>> Get(long id)
    {
        var affiliate = await _affiliateRepository.Query().Include(x => x.Address).AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (affiliate == null)
        {
            return Result.Fail<AffiliateDetail>(ResultErrors.NotFound);
        }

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
            IsActive = affiliate.IsActive,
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
        _affiliateRepository.Add(affiliate);
        await _affiliateRepository.SaveChangesAsync();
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
        affiliate.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _affiliateRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> Delete(long id)
    {
        var affiliate = await _affiliateRepository.Query().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (affiliate == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        affiliate.IsDeleted = true;
        affiliate.IsActive = false;
        affiliate.FriendlyUrlName = null;
        affiliate.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _affiliateRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<IList<AffiliateOption>> GetOptions() =>
        await _affiliateRepository.Query()
            .Where(x => !x.IsDeleted)
            .OrderBy(x => x.Address.ContactName)
            .Select(x => new AffiliateOption(x.Id, x.Address.ContactName, x.IsActive))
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
        return Result.Ok(query.ToSmartTableResult(param, x => new AffiliateOrderItem
        {
            Id = x.Id,
            CreatedOn = x.CreatedOn,
            CustomerId = x.CustomerId,
            CustomerName = x.Customer.FullName,
            OrderStatus = x.OrderStatus.ToString(),
            OrderTotal = x.OrderTotal
        }));
    }

    /// <summary>Checks the form; the value is the normalized friendly name (null = none).</summary>
    private async Task<Result<string>> Validate(AffiliateForm form, long? id)
    {
        if (form == null)
        {
            return Result.Fail<string>("Thiếu dữ liệu cộng tác viên.");
        }

        if (string.IsNullOrWhiteSpace(form.ContactName))
        {
            return Result.Fail<string>("Nhập tên cộng tác viên.");
        }

        if (!string.IsNullOrWhiteSpace(form.Email) && !MailAddress.TryCreate(form.Email.Trim(), out _))
        {
            return Result.Fail<string>("Email không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(form.CountryId) || form.StateOrProvinceId is not > 0
            || !await _stateRepository.Query().AnyAsync(x => x.Id == form.StateOrProvinceId && x.CountryId == form.CountryId))
        {
            return Result.Fail<string>("Chọn quốc gia và tỉnh / thành.");
        }

        var friendlyName = AffiliateService.NormalizeFriendlyName(form.FriendlyUrlName);
        if (friendlyName == null && !string.IsNullOrWhiteSpace(form.FriendlyUrlName))
        {
            return Result.Fail<string>("Tên trong liên kết cần có chữ hoặc số.");
        }

        if (friendlyName != null && await _affiliateRepository.Query().AnyAsync(x => x.FriendlyUrlName == friendlyName && x.Id != id))
        {
            return Result.Fail<string>($"Tên trong liên kết “{friendlyName}” đã được cộng tác viên khác dùng.");
        }

        return Result.Ok(friendlyName);
    }

    private static void Apply(Affiliate affiliate, AffiliateForm form, string friendlyName)
    {
        static string Clean(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        affiliate.IsActive = form.IsActive;
        affiliate.Email = Clean(form.Email);
        affiliate.Company = Clean(form.Company);
        affiliate.FriendlyUrlName = friendlyName;
        affiliate.AdminComment = HtmlContent.SanitizeOrNull(form.AdminComment);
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
}
