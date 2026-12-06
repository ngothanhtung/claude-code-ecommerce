using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Security;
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

    Task<Result<StaffCreated>> Create(StaffForm model);

    Task<Result> Update(long id, StaffForm model);

    /// <summary>Soft-deletes the account (the email stays taken) and ends its sessions.</summary>
    Task<Result> Delete(long id);

    /// <summary>Ends every session of the account (new security stamp).</summary>
    Task<Result> SignOutEverywhere(long id);

    /// <summary>Emails a link to set a new password (the invitation again when no password was ever set).</summary>
    Task<Result> SendPasswordReset(long id);

    /// <summary>Turns two-step sign-in off (lost phone): the staff member signs in with the password and may set it up again.</summary>
    Task<Result> ResetTwoFactor(long id);
}

public class StaffAdminService(IRepository<User> userRepository, IRepository<Role> roleRepository, UserManager<User> userManager,
    IBackOfficeContext backOfficeContext, IPermissionService permissions, IStaffAccountEmailService accountEmails) : IStaffAdminService
{
    /// <summary>Seeded admin role (full access).</summary>
    public const long AdminRoleId = 1;

    public const string LastAdmin = "Cửa hàng phải còn ít nhất một quản trị viên đang hoạt động.";
    public const string NotYourself = "Bạn không thể khoá, xoá hay bỏ quyền quản trị của chính mình.";
    public const string RolesRequired = "Chọn ít nhất một vai trò nhân sự.";
    public const string RoleEscalation = "Bạn chỉ được gán vai trò có quyền nằm trong quyền của chính bạn.";
    public const string AboveYou = "Nhân sự này có quyền mà bạn không có, bạn không thể thay đổi tài khoản của họ.";

    private readonly IRepository<User> _userRepository = userRepository;
    private readonly IRepository<Role> _roleRepository = roleRepository;
    private readonly UserManager<User> _userManager = userManager;
    private readonly IBackOfficeContext _backOfficeContext = backOfficeContext;
    private readonly IPermissionService _permissions = permissions;
    private readonly IStaffAccountEmailService _accountEmails = accountEmails;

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

        // Which roles grant nothing beyond the signed-in user's permissions (rows holding others are read only for them).
        var withinMine = await RolesWithinMine();
        return query.ToSmartTableResultNoProjection(param,
            user => new StaffListItem(user.Id, user.Email, user.FullName, user.CreatedOn, user.Roles.Select(x => x.Role.Name), user.IsActive, user.Id == currentId,
                user.LastSignedInOn, user.TwoFactorEnabled, user.PasswordHash == null, user.Roles.All(x => withinMine.Contains(x.RoleId))));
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
            IsCurrentUser = user.Id == (await _backOfficeContext.GetUser()).Id,
            CanEdit = await MayAssign(user.Roles.Select(x => x.RoleId)),
            LastSignedInOn = user.LastSignedInOn,
            TwoFactorEnabled = user.TwoFactorEnabled,
            IsPendingInvite = user.PasswordHash == null
        };
    }

    public async Task<Result<StaffCreated>> Create(StaffForm model)
    {
        if (string.IsNullOrEmpty(model.Password) && !model.SendInvite)
        {
            return Result.Fail<StaffCreated>("Nhập mật khẩu cho tài khoản mới hoặc chọn gửi lời mời qua email.");
        }

        if (await CheckRoles(model.RoleIds) is { } roleError)
        {
            return Result.Fail<StaffCreated>(roleError);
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

        var result = string.IsNullOrEmpty(model.Password) ? await _userManager.CreateAsync(user) : await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            return Result.Fail<StaffCreated>(result.Describe());
        }

        string warning = null;
        if (model.SendInvite)
        {
            var sent = await _accountEmails.SendInvite(user);
            warning = sent.Success ? null : "Đã tạo tài khoản nhưng chưa gửi được lời mời: " + sent.Error;
        }

        return Result.Ok(new StaffCreated(user.Id, warning));
    }

    public async Task<Result> Update(long id, StaffForm model)
    {
        var user = await Staff().Include(x => x.Roles).FirstOrDefaultAsync(x => x.Id == id);
        if (user == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (!await MayAssign(user.Roles.Select(x => x.RoleId)))
        {
            return Result.Fail(AboveYou);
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

        if (!await MayAssign(user.Roles.Select(x => x.RoleId)))
        {
            return Result.Fail(AboveYou);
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
        var found = await FindManageable(id);
        if (!found.Success)
        {
            return found;
        }

        var result = await _userManager.UpdateSecurityStampAsync(found.Value);
        return result.Succeeded ? Result.Ok() : Result.Fail(result.Describe());
    }

    public async Task<Result> SendPasswordReset(long id)
    {
        var found = await FindManageable(id);
        if (!found.Success)
        {
            return found;
        }

        var user = found.Value;
        if (!user.IsActive)
        {
            return Result.Fail("Tài khoản đang bị khoá, hãy mở khoá trước khi gửi email.");
        }

        return user.PasswordHash == null ? await _accountEmails.SendInvite(user) : await _accountEmails.SendPasswordReset(user);
    }

    public async Task<Result> ResetTwoFactor(long id)
    {
        var found = await FindManageable(id);
        if (!found.Success)
        {
            return found;
        }

        var user = found.Value;
        await _userManager.SetTwoFactorEnabledAsync(user, false);
        await _userManager.ResetAuthenticatorKeyAsync(user);
        // Also renews the security stamp: the account signs in again with the password only.
        var result = await _userManager.UpdateSecurityStampAsync(user);
        return result.Succeeded ? Result.Ok() : Result.Fail(result.Describe());
    }

    /// <summary>A staff account the signed-in user may change (it holds no permission they lack).</summary>
    private async Task<Result<User>> FindManageable(long id)
    {
        var user = await Staff().Include(x => x.Roles).FirstOrDefaultAsync(x => x.Id == id);
        if (user == null)
        {
            return Result.Fail<User>(ResultErrors.NotFound);
        }

        return await MayAssign(user.Roles.Select(x => x.RoleId)) ? Result.Ok(user) : Result.Fail<User>(AboveYou);
    }

    /// <summary>
    /// The roles grant nothing the signed-in user lacks: an admin may give any role, others only roles within their own
    /// permissions (never the admin role), and they cannot change accounts that hold more than they do.
    /// </summary>
    private async Task<bool> MayAssign(IEnumerable<long> roleIds)
    {
        if (_backOfficeContext.IsAdministrator)
        {
            return true;
        }

        var ids = roleIds.Distinct().ToList();
        var names = await _roleRepository.Query().Where(x => ids.Contains(x.Id)).Select(x => x.NormalizedName).ToListAsync();
        var mine = await _backOfficeContext.GetPermissions();
        return (await _permissions.GetGrantedForRoles(names)).All(mine.Contains);
    }

    private async Task<HashSet<long>> RolesWithinMine()
    {
        var roles = await _roleRepository.Query().Where(x => x.Scope == AccountType.Staff).Select(x => new { x.Id, x.NormalizedName }).ToListAsync();
        if (_backOfficeContext.IsAdministrator)
        {
            return [.. roles.Select(x => x.Id)];
        }

        var mine = await _backOfficeContext.GetPermissions();
        var within = new HashSet<long>();
        foreach (var role in roles)
        {
            if ((await _permissions.GetGrantedForRoles([role.NormalizedName])).All(mine.Contains))
            {
                within.Add(role.Id);
            }
        }

        return within;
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
        if (staffRoles != ids.Count)
        {
            return "Chỉ được chọn vai trò dành cho nhân sự.";
        }

        return await MayAssign(ids) ? null : RoleEscalation;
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
