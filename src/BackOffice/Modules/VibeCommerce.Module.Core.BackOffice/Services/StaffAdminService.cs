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
/// Back-office staff accounts (<see cref="AccountType.Staff"/>): profile, staff roles, active switch, password and
/// "sign out everywhere". The store always keeps one active admin, and nobody disables or deletes their own account.
/// </summary>
public interface IStaffAdminService
{
    Task<SmartTableResult<StaffListItem>> GetGrid(SmartTableParam param);

    Task<StaffForm> Get(long id);

    Task<Result<long>> Create(StaffForm model);

    Task<Result> Update(long id, StaffForm model);

    /// <summary>Soft-deletes the account (the email stays taken) and ends its sessions.</summary>
    Task<Result> Delete(long id);

    /// <summary>Ends every session of the account (new security stamp).</summary>
    Task<Result> SignOutEverywhere(long id);
}

public class StaffAdminService(IRepository<User> userRepository, IRepository<Role> roleRepository, UserManager<User> userManager,
    IBackOfficeContext backOfficeContext) : IStaffAdminService
{
    /// <summary>Seeded admin role (full access).</summary>
    public const long AdminRoleId = 1;

    public const string LastAdmin = "Cửa hàng phải còn ít nhất một quản trị viên đang hoạt động.";
    public const string NotYourself = "Bạn không thể khoá, xoá hay bỏ quyền quản trị của chính mình.";
    public const string RolesRequired = "Chọn ít nhất một vai trò nhân sự.";

    private readonly IRepository<User> _userRepository = userRepository;
    private readonly IRepository<Role> _roleRepository = roleRepository;
    private readonly UserManager<User> _userManager = userManager;
    private readonly IBackOfficeContext _backOfficeContext = backOfficeContext;

    private IQueryable<User> Staff() => _userRepository.Query().Where(x => x.AccountType == AccountType.Staff && !x.IsDeleted);

    public async Task<SmartTableResult<StaffListItem>> GetGrid(SmartTableParam param)
    {
        var currentId = (await _backOfficeContext.GetUser()).Id;
        var query = Staff().Include(x => x.Roles).ThenInclude(x => x.Role).AsQueryable();

        var filter = param.ReadFilter<StaffGridFilter>();
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var byName = query.WhereContainsText(x => x.FullName, filter.Search).Select(x => x.Id);
            var byEmail = query.WhereContainsText(x => x.Email, filter.Search).Select(x => x.Id);
            query = query.Where(x => byName.Contains(x.Id) || byEmail.Contains(x.Id));
        }

        if (filter.RoleIds.Count > 0)
        {
            query = query.Where(x => x.Roles.Any(r => filter.RoleIds.Contains(r.RoleId)));
        }

        if (filter.Status.Contains("active") != filter.Status.Contains("inactive"))
        {
            var active = filter.Status.Contains("active");
            query = query.Where(x => x.IsActive == active);
        }

        query = query.WhereInDateRange(x => x.CreatedOn, filter.Created);

        return query.ToSmartTableResultNoProjection(param,
            user => new StaffListItem(user.Id, user.Email, user.FullName, user.CreatedOn, user.Roles.Select(x => x.Role.Name), user.IsActive, user.Id == currentId));
    }

    public async Task<StaffForm> Get(long id)
    {
        var user = await Staff().Include(x => x.Roles).FirstOrDefaultAsync(x => x.Id == id);
        return user == null ? null : new StaffForm
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            RoleIds = [.. user.Roles.Select(x => x.RoleId)],
            IsActive = user.IsActive,
            IsCurrentUser = user.Id == (await _backOfficeContext.GetUser()).Id
        };
    }

    public async Task<Result<long>> Create(StaffForm model)
    {
        if (string.IsNullOrEmpty(model.Password))
        {
            return Result.Fail<long>("Nhập mật khẩu cho tài khoản mới.");
        }

        if (await CheckRoles(model.RoleIds) is { } roleError)
        {
            return Result.Fail<long>(roleError);
        }

        var user = new User
        {
            AccountType = AccountType.Staff,
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName,
            PhoneNumber = model.PhoneNumber,
            IsActive = model.IsActive
        };
        foreach (var roleId in model.RoleIds.Distinct())
        {
            user.Roles.Add(new UserRole { RoleId = roleId, User = user });
        }

        var result = await _userManager.CreateAsync(user, model.Password);
        return result.Succeeded ? Result.Ok(user.Id) : Result.Fail<long>(result.Describe());
    }

    public async Task<Result> Update(long id, StaffForm model)
    {
        var user = await Staff().Include(x => x.Roles).FirstOrDefaultAsync(x => x.Id == id);
        if (user == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (await CheckRoles(model.RoleIds) is { } roleError)
        {
            return Result.Fail(roleError);
        }

        var wasAdmin = user.IsActive && user.Roles.Any(x => x.RoleId == AdminRoleId);
        var staysAdmin = model.IsActive && model.RoleIds.Contains(AdminRoleId);
        if (wasAdmin && !staysAdmin)
        {
            if (user.Id == (await _backOfficeContext.GetUser()).Id)
            {
                return Result.Fail(NotYourself);
            }

            if (!await OtherActiveAdmin(user.Id))
            {
                return Result.Fail(LastAdmin);
            }
        }
        else if (!model.IsActive && user.IsActive && user.Id == (await _backOfficeContext.GetUser()).Id)
        {
            return Result.Fail(NotYourself);
        }

        var rolesChanged = !user.Roles.Select(x => x.RoleId).ToHashSet().SetEquals(model.RoleIds);
        var disabled = user.IsActive && !model.IsActive;

        user.Email = model.Email;
        user.UserName = model.Email;
        user.FullName = model.FullName;
        user.PhoneNumber = model.PhoneNumber;
        user.IsActive = model.IsActive;
        user.LatestUpdatedOn = DateTimeOffset.UtcNow;
        SyncRoles(model.RoleIds, user);

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return Result.Fail(result.Describe());
        }

        if (!string.IsNullOrEmpty(model.Password))
        {
            // Also renews the security stamp.
            return await _userManager.SetPassword(user, model.Password);
        }

        if (rolesChanged || disabled)
        {
            await _userManager.UpdateSecurityStampAsync(user);
        }

        return Result.Ok();
    }

    public async Task<Result> Delete(long id)
    {
        var user = await Staff().Include(x => x.Roles).FirstOrDefaultAsync(x => x.Id == id);
        if (user == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (user.Id == (await _backOfficeContext.GetUser()).Id)
        {
            return Result.Fail(NotYourself);
        }

        if (user.IsActive && user.Roles.Any(x => x.RoleId == AdminRoleId) && !await OtherActiveAdmin(user.Id))
        {
            return Result.Fail(LastAdmin);
        }

        user.IsDeleted = true;
        user.IsActive = false;
        user.LockoutEnabled = true;
        user.LockoutEnd = DateTimeOffset.UtcNow.AddYears(200);
        var result = await _userManager.UpdateSecurityStampAsync(user);
        return result.Succeeded ? Result.Ok() : Result.Fail(result.Describe());
    }

    public async Task<Result> SignOutEverywhere(long id)
    {
        var user = await Staff().FirstOrDefaultAsync(x => x.Id == id);
        if (user == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        var result = await _userManager.UpdateSecurityStampAsync(user);
        return result.Succeeded ? Result.Ok() : Result.Fail(result.Describe());
    }

    /// <summary>Null when every role exists and is a staff role, and there is at least one; else the message.</summary>
    private async Task<string> CheckRoles(IList<long> roleIds)
    {
        if (roleIds.Count == 0)
        {
            return RolesRequired;
        }

        var ids = roleIds.Distinct().ToList();
        var staffRoles = await _roleRepository.Query().CountAsync(x => ids.Contains(x.Id) && x.Scope == AccountType.Staff);
        return staffRoles == ids.Count ? null : "Chỉ được chọn vai trò dành cho nhân sự.";
    }

    private Task<bool> OtherActiveAdmin(long userId) =>
        Staff().AnyAsync(x => x.Id != userId && x.IsActive && x.Roles.Any(r => r.RoleId == AdminRoleId));

    private static void SyncRoles(IList<long> roleIds, User user)
    {
        foreach (var roleId in roleIds.Distinct().Where(roleId => user.Roles.All(x => x.RoleId != roleId)))
        {
            user.Roles.Add(new UserRole { RoleId = roleId, User = user });
        }

        foreach (var removed in user.Roles.Where(x => !roleIds.Contains(x.RoleId)).ToList())
        {
            removed.User = null;
            user.Roles.Remove(removed);
        }
    }
}
