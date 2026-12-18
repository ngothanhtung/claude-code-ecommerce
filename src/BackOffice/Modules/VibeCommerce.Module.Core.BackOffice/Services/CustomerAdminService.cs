using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.BackOffice.Services;

/// <summary>
/// Customer accounts (<see cref="AccountType.Customer"/>: registered customers and guests) and their customer groups.
/// Staff accounts are managed by <see cref="IStaffAdminService"/> and never show up here.
/// </summary>
public interface ICustomerAdminService
{
    /// <summary>Up to 5 customers matching a name and/or email (customer pickers).</summary>
    Task<IList<UserQuickSearchItem>> QuickSearch(UserSearchOption option);

    SmartTableResult<CustomerListItem> GetGrid(SmartTableParam param);

    Task<CustomerForm> Get(long id);

    /// <summary>Creates a registered customer (role "customer"; Identity validates email and password) and returns its id.</summary>
    Task<Result<long>> Create(CustomerForm model);

    /// <summary>Saves the profile, groups and referring affiliate; sets a new password when one is given.</summary>
    Task<Result> Update(long id, CustomerForm model);

    /// <summary>Soft-deletes the account and locks it out.</summary>
    Task<Result> Delete(long id);
}

public class CustomerAdminService(IRepository<User> userRepository, UserManager<User> userManager, IRepository<Affiliate> affiliateRepository) : ICustomerAdminService
{
    /// <summary>Seeded roles of customer accounts.</summary>
    public const long CustomerRoleId = 2, GuestRoleId = 3;

    private readonly IRepository<Affiliate> _affiliateRepository = affiliateRepository;
    private readonly IRepository<User> _userRepository = userRepository;
    private readonly UserManager<User> _userManager = userManager;

    /// <summary>Customer accounts, without the cash registers' technical "Khách lẻ" account (<see cref="WalkInCustomer"/>).</summary>
    private IQueryable<User> Customers() => _userRepository.Query()
        .Where(x => x.AccountType == AccountType.Customer && !x.IsDeleted && x.NormalizedUserName != WalkInCustomer.NormalizedUserName);

    public async Task<IList<UserQuickSearchItem>> QuickSearch(UserSearchOption option)
    {
        var query = Customers();
        if (!string.IsNullOrWhiteSpace(option.Name))
        {
            query = query.WhereContainsText(x => x.FullName, option.Name);
        }

        if (!string.IsNullOrWhiteSpace(option.Email))
        {
            query = query.WhereContainsText(x => x.Email, option.Email);
        }

        return await query.Take(5).Select(x => new UserQuickSearchItem(x.Id, x.FullName, x.Email, x.PhoneNumber)).ToListAsync();
    }

    public SmartTableResult<CustomerListItem> GetGrid(SmartTableParam param)
    {
        var query = Customers()
            .Include(x => x.Roles).ThenInclude(x => x.Role)
            .Include(x => x.CustomerGroups).ThenInclude(x => x.CustomerGroup)
            .AsQueryable();

        var filter = param.ReadFilter<CustomerGridFilter>();
        if (!string.IsNullOrWhiteSpace(filter.Email))
        {
            query = query.WhereContainsText(x => x.Email, filter.Email);
        }

        if (!string.IsNullOrWhiteSpace(filter.FullName))
        {
            query = query.WhereContainsText(x => x.FullName, filter.FullName);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var byName = query.WhereContainsText(x => x.FullName, filter.Search).Select(x => x.Id);
            var byEmail = query.WhereContainsText(x => x.Email, filter.Search).Select(x => x.Id);
            query = query.Where(x => byName.Contains(x.Id) || byEmail.Contains(x.Id));
        }

        if (filter.RoleId.HasValue)
        {
            query = query.Where(x => x.Roles.Any(r => r.RoleId == filter.RoleId.Value));
        }

        if (filter.CustomerGroupId.HasValue)
        {
            query = query.Where(x => x.CustomerGroups.Any(g => g.CustomerGroupId == filter.CustomerGroupId.Value));
        }

        if (filter.CustomerGroupIds.Count > 0)
        {
            query = query.Where(x => x.CustomerGroups.Any(g => filter.CustomerGroupIds.Contains(g.CustomerGroupId)));
        }

        query = query.WhereInDateRange(x => x.CreatedOn, filter.Created);

        return query.ToSmartTableResultNoProjection(param,
            user => new CustomerListItem(user.Id, user.Email, user.FullName, user.CreatedOn,
                user.Roles.Select(x => x.Role.Name), user.CustomerGroups.Select(x => x.CustomerGroup.Name)));
    }

    public async Task<CustomerForm> Get(long id)
    {
        var user = await Customers()
            .Include(x => x.Roles)
            .Include(x => x.CustomerGroups)
            .FirstOrDefaultAsync(x => x.Id == id);
        return user == null ? null : new CustomerForm
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            AffiliateId = user.AffiliateId,
            IsGuest = user.Roles.All(x => x.RoleId == GuestRoleId),
            CustomerGroupIds = [.. user.CustomerGroups.Select(x => x.CustomerGroupId)]
        };
    }

    public async Task<Result<long>> Create(CustomerForm model)
    {
        if (string.IsNullOrEmpty(model.Password))
        {
            return Result.Fail<long>("Nhập mật khẩu cho tài khoản mới.");
        }

        if (!await AffiliateUsable(model.AffiliateId, null))
        {
            return Result.Fail<long>(AffiliateNotFound);
        }

        var user = new User
        {
            AccountType = AccountType.Customer,
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName,
            PhoneNumber = model.PhoneNumber,
            AffiliateId = model.AffiliateId
        };
        user.Roles.Add(new UserRole { RoleId = CustomerRoleId, User = user });
        SyncCustomerGroups(model, user);

        var result = await _userManager.CreateAsync(user, model.Password);
        return result.Succeeded ? Result.Ok(user.Id) : Result.Fail<long>(result.Describe());
    }

    public async Task<Result> Update(long id, CustomerForm model)
    {
        var user = await Customers()
            .Include(x => x.CustomerGroups)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (user == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (!await AffiliateUsable(model.AffiliateId, user.AffiliateId))
        {
            return Result.Fail(AffiliateNotFound);
        }

        user.Email = model.Email;
        user.UserName = model.Email;
        user.FullName = model.FullName;
        user.PhoneNumber = model.PhoneNumber;
        user.AffiliateId = model.AffiliateId;
        SyncCustomerGroups(model, user);

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return Result.Fail(result.Describe());
        }

        return string.IsNullOrEmpty(model.Password) ? Result.Ok() : await _userManager.SetPassword(user, model.Password);
    }

    public async Task<Result> Delete(long id)
    {
        var user = await Customers().FirstOrDefaultAsync(x => x.Id == id);
        if (user == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        user.IsDeleted = true;
        user.LockoutEnabled = true;
        user.LockoutEnd = DateTimeOffset.UtcNow.AddYears(200);
        await _userRepository.SaveChangesAsync();
        return Result.Ok();
    }

    private const string AffiliateNotFound = "Cộng tác viên không tồn tại hoặc đã bị xoá.";

    /// <summary>No affiliate, the one already set, or one not deleted.</summary>
    private async Task<bool> AffiliateUsable(long? affiliateId, long? current) =>
        affiliateId == null || affiliateId == current || await _affiliateRepository.Query().AnyAsync(x => x.Id == affiliateId && !x.IsDeleted);

    private static void SyncCustomerGroups(CustomerForm model, User user)
    {
        foreach (var groupId in model.CustomerGroupIds.Where(groupId => user.CustomerGroups.All(x => x.CustomerGroupId != groupId)))
        {
            user.CustomerGroups.Add(new CustomerGroupUser { CustomerGroupId = groupId, User = user });
        }

        foreach (var removed in user.CustomerGroups.Where(x => !model.CustomerGroupIds.Contains(x.CustomerGroupId)).ToList())
        {
            removed.User = null;
            user.CustomerGroups.Remove(removed);
        }
    }
}

/// <summary>Identity helpers shared by the customer and staff admin services.</summary>
public static class AccountAdminExtensions
{
    public static string Describe(this IdentityResult result) => string.Join(" ", result.Errors.Select(x => x.Description));

    /// <summary>Replaces the password (validated by the password policy); the security stamp changes, so other sessions end.</summary>
    public static async Task<Result> SetPassword(this UserManager<User> userManager, User user, string password)
    {
        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var result = await userManager.ResetPasswordAsync(user, token, password);
        return result.Succeeded ? Result.Ok() : Result.Fail(result.Describe());
    }
}
