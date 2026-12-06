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

/// <summary>User accounts (customers, vendors, admins), their roles and customer groups.</summary>
public interface IUserAdminService
{
    /// <summary>Up to 5 users matching a name and/or email (customer pickers).</summary>
    Task<IList<UserQuickSearchItem>> QuickSearch(UserSearchOption option);

    SmartTableResult<UserListItem> GetGrid(SmartTableParam param);

    Task<UserForm> Get(long id);

    /// <summary>Creates the account (Identity validates email and password) and returns its id.</summary>
    Task<Result<long>> Create(UserForm model);

    Task<Result> Update(long id, UserForm model);

    /// <summary>Soft-deletes the account and locks it out.</summary>
    Task<Result> Delete(long id);
}

public class UserAdminService(IRepository<User> userRepository, UserManager<User> userManager, IRepository<Affiliate> affiliateRepository) : IUserAdminService
{
    private readonly IRepository<Affiliate> _affiliateRepository = affiliateRepository;
    private readonly IRepository<User> _userRepository = userRepository;
    private readonly UserManager<User> _userManager = userManager;

    public async Task<IList<UserQuickSearchItem>> QuickSearch(UserSearchOption option)
    {
        var query = _userRepository.Query().Where(x => !x.IsDeleted);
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

    public SmartTableResult<UserListItem> GetGrid(SmartTableParam param)
    {
        var query = _userRepository.Query()
            .Include(x => x.Roles).ThenInclude(x => x.Role)
            .Include(x => x.CustomerGroups).ThenInclude(x => x.CustomerGroup)
            .Where(x => !x.IsDeleted);

        var filter = param.ReadFilter<UserGridFilter>();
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
            user => new UserListItem(user.Id, user.Email, user.FullName, user.CreatedOn,
                user.Roles.Select(x => x.Role.Name), user.CustomerGroups.Select(x => x.CustomerGroup.Name)));
    }

    public async Task<UserForm> Get(long id)
    {
        var user = await _userRepository.Query()
            .Include(x => x.Roles)
            .Include(x => x.CustomerGroups)
            .FirstOrDefaultAsync(x => x.Id == id);
        return user == null ? null : new UserForm
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            VendorId = user.VendorId,
            AffiliateId = user.AffiliateId,
            RoleIds = [.. user.Roles.Select(x => x.RoleId)],
            CustomerGroupIds = [.. user.CustomerGroups.Select(x => x.CustomerGroupId)]
        };
    }

    public async Task<Result<long>> Create(UserForm model)
    {
        var user = new User
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName,
            PhoneNumber = model.PhoneNumber,
            VendorId = model.VendorId
        };
        if (!await AffiliateUsable(model.AffiliateId, null))
        {
            return Result.Fail<long>(AffiliateNotFound);
        }

        user.AffiliateId = model.AffiliateId;
        SyncRoles(model, user);
        SyncCustomerGroups(model, user);

        var result = await _userManager.CreateAsync(user, model.Password);
        return result.Succeeded ? Result.Ok(user.Id) : Result.Fail<long>(Errors(result));
    }

    public async Task<Result> Update(long id, UserForm model)
    {
        var user = await _userRepository.Query()
            .Include(x => x.Roles)
            .Include(x => x.CustomerGroups)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (user == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        user.Email = model.Email;
        user.UserName = model.Email;
        user.FullName = model.FullName;
        user.PhoneNumber = model.PhoneNumber;
        user.VendorId = model.VendorId;
        if (!await AffiliateUsable(model.AffiliateId, user.AffiliateId))
        {
            return Result.Fail(AffiliateNotFound);
        }

        user.AffiliateId = model.AffiliateId;
        SyncRoles(model, user);
        SyncCustomerGroups(model, user);

        var result = await _userManager.UpdateAsync(user);
        return result.Succeeded ? Result.Ok() : Result.Fail(Errors(result));
    }

    public async Task<Result> Delete(long id)
    {
        var user = await _userRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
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

    private static void SyncRoles(UserForm model, User user)
    {
        foreach (var roleId in model.RoleIds.Where(roleId => user.Roles.All(x => x.RoleId != roleId)))
        {
            user.Roles.Add(new UserRole { RoleId = roleId, User = user });
        }

        foreach (var removed in user.Roles.Where(x => !model.RoleIds.Contains(x.RoleId)).ToList())
        {
            removed.User = null;
            user.Roles.Remove(removed);
        }
    }

    private static void SyncCustomerGroups(UserForm model, User user)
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

    private static string Errors(IdentityResult result) => string.Join(" ", result.Errors.Select(x => x.Description));
}
