using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.BackOffice.Services;

/// <summary>
/// Staff roles (<see cref="Role.Scope"/> = Staff) and their permissions (role claims). The admin role holds every permission
/// and is not editable; seeded roles keep their name. A staff member who is not an admin only grants permissions they
/// hold themselves and only changes roles that grant nothing more than they hold, so nobody can raise their own access.
/// </summary>
public interface IRoleAdminService
{
    IReadOnlyList<PermissionGroup> GetCatalog();

    Task<IList<RoleListItem>> GetList();

    Task<RoleForm> Get(long id);

    /// <summary>Staff roles for the staff form, with whether the signed-in user may assign each.</summary>
    Task<IList<StaffRoleOption>> GetAssignable();

    Task<Result<long>> Create(RoleForm model);

    Task<Result> Update(long id, RoleForm model);

    /// <summary>Only custom roles nobody holds.</summary>
    Task<Result> Delete(long id);
}

public class RoleAdminService(VibeDbContext dbContext, RoleManager<Role> roleManager, IPermissionService permissions,
    IBackOfficeContext backOfficeContext) : IRoleAdminService
{
    public const string Escalation = "Bạn chỉ được cấp những quyền mà chính bạn đang có.";
    public const string NotEditable = "Vai trò này có quyền mà bạn không có, bạn không thể thay đổi nó.";
    public const string AdminNotEditable = "Vai trò quản trị viên luôn có toàn quyền, không chỉnh sửa được.";
    public const string SystemRole = "Vai trò hệ thống không đổi tên hay xoá được.";
    public const string DuplicateName = "Đã có vai trò mang tên này.";

    private readonly VibeDbContext _dbContext = dbContext;
    private readonly RoleManager<Role> _roleManager = roleManager;
    private readonly IPermissionService _permissions = permissions;
    private readonly IBackOfficeContext _backOfficeContext = backOfficeContext;

    private IQueryable<Role> StaffRoles() => _dbContext.Set<Role>().Where(x => x.Scope == AccountType.Staff);

    private static bool IsAdminRole(Role role) => role.NormalizedName == PermissionService.AdminRoleNormalized;

    public IReadOnlyList<PermissionGroup> GetCatalog() =>
        [.. _permissions.Catalog.GroupBy(x => x.Group).Select(g => new PermissionGroup(g.Key, [.. g.Select(p => new PermissionItem(p.Name, p.Label, p.Description))]))];

    public async Task<IList<RoleListItem>> GetList()
    {
        var roles = await StaffRoles().OrderBy(x => x.Id)
            .Select(x => new { Role = x, UserCount = x.Users.Count(u => !u.User.IsDeleted && u.User.AccountType == AccountType.Staff) })
            .ToListAsync();
        var stored = await _permissions.GetRolePermissions();
        var mine = await _backOfficeContext.GetPermissions();
        var all = _permissions.Catalog.Count;

        return [.. roles.Select(x =>
        {
            var admin = IsAdminRole(x.Role);
            var granted = admin ? null : Known(stored.GetValueOrDefault(x.Role.NormalizedName));
            return new RoleListItem(x.Role.Id, x.Role.Name, x.Role.Description, x.Role.IsSystem, admin, x.UserCount,
                admin ? all : granted.Count, !admin && Within(granted, mine));
        })];
    }

    public async Task<RoleForm> Get(long id)
    {
        var role = await StaffRoles().FirstOrDefaultAsync(x => x.Id == id);
        if (role == null)
        {
            return null;
        }

        var admin = IsAdminRole(role);
        var granted = admin ? [.. _permissions.Catalog.Select(x => x.Name)] : Known((await _permissions.GetRolePermissions()).GetValueOrDefault(role.NormalizedName));
        return new RoleForm
        {
            Id = role.Id,
            Name = role.Name,
            Description = role.Description,
            Permissions = [.. _permissions.Catalog.Select(x => x.Name).Where(granted.Contains)],
            IsSystem = role.IsSystem,
            IsAdmin = admin,
            CanEdit = !admin && Within(granted, await _backOfficeContext.GetPermissions()),
            UserCount = await _dbContext.Set<UserRole>().CountAsync(x => x.RoleId == id && !x.User.IsDeleted && x.User.AccountType == AccountType.Staff)
        };
    }

    public async Task<IList<StaffRoleOption>> GetAssignable()
    {
        var roles = await StaffRoles().OrderBy(x => x.Id).ToListAsync();
        var stored = await _permissions.GetRolePermissions();
        var mine = await _backOfficeContext.GetPermissions();
        var isAdministrator = _backOfficeContext.IsAdministrator;
        return [.. roles.Select(x =>
        {
            var admin = IsAdminRole(x);
            var canAssign = isAdministrator || (!admin && Within(PermissionNames.Expand(stored.GetValueOrDefault(x.NormalizedName) ?? []), mine));
            return new StaffRoleOption(x.Id, x.Name, x.Description, admin, canAssign);
        })];
    }

    public async Task<Result<long>> Create(RoleForm model)
    {
        var error = await CheckPermissions(model.Permissions) ?? await CheckName(model.Name, null);
        if (error != null)
        {
            return Result.Fail<long>(error);
        }

        var role = new Role { Name = model.Name.Trim(), Description = Clean(model.Description), Scope = AccountType.Staff };
        var result = await _roleManager.CreateAsync(role);
        if (!result.Succeeded)
        {
            return Result.Fail<long>(result.Describe());
        }

        await SyncPermissions(role.Id, model.Permissions);
        return Result.Ok(role.Id);
    }

    public async Task<Result> Update(long id, RoleForm model)
    {
        var role = await StaffRoles().FirstOrDefaultAsync(x => x.Id == id);
        if (role == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (IsAdminRole(role))
        {
            return Result.Fail(AdminNotEditable);
        }

        if (!await MayChange(role))
        {
            return Result.Fail(NotEditable);
        }

        if (await CheckPermissions(model.Permissions) is { } error)
        {
            return Result.Fail(error);
        }

        var name = model.Name.Trim();
        if (name != role.Name)
        {
            if (role.IsSystem)
            {
                return Result.Fail(SystemRole);
            }

            if (await CheckName(name, role.Id) is { } nameError)
            {
                return Result.Fail(nameError);
            }

            role.Name = name;
        }

        role.Description = Clean(model.Description);
        var result = await _roleManager.UpdateAsync(role);
        if (!result.Succeeded)
        {
            return Result.Fail(result.Describe());
        }

        await SyncPermissions(role.Id, model.Permissions);
        return Result.Ok();
    }

    public async Task<Result> Delete(long id)
    {
        var role = await StaffRoles().FirstOrDefaultAsync(x => x.Id == id);
        if (role == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (role.IsSystem)
        {
            return Result.Fail(SystemRole);
        }

        if (!await MayChange(role))
        {
            return Result.Fail(NotEditable);
        }

        // Deleted staff accounts keep their rows; they no longer sign in, so they do not block the deletion.
        var holders = await _dbContext.Set<UserRole>().CountAsync(x => x.RoleId == id && !x.User.IsDeleted);
        if (holders > 0)
        {
            return Result.Fail($"Vai trò đang được gán cho {holders} tài khoản, hãy bỏ vai trò khỏi các tài khoản đó trước.");
        }

        _dbContext.Set<UserRole>().RemoveRange(_dbContext.Set<UserRole>().Where(x => x.RoleId == id));
        _dbContext.Set<IdentityRoleClaim<long>>().RemoveRange(_dbContext.Set<IdentityRoleClaim<long>>().Where(x => x.RoleId == id));
        await _dbContext.SaveChangesAsync();
        var result = await _roleManager.DeleteAsync(role);
        _permissions.Invalidate();
        return result.Succeeded ? Result.Ok() : Result.Fail(result.Describe());
    }

    /// <summary>The role grants nothing the signed-in user lacks.</summary>
    private async Task<bool> MayChange(Role role) =>
        _backOfficeContext.IsAdministrator
        || Within(Known((await _permissions.GetRolePermissions()).GetValueOrDefault(role.NormalizedName)), await _backOfficeContext.GetPermissions());

    private async Task<string> CheckPermissions(IList<string> requested)
    {
        if (requested.FirstOrDefault(x => !_permissions.IsKnown(x)) is { } unknown)
        {
            return $"Quyền không tồn tại: {unknown}.";
        }

        if (!_backOfficeContext.IsAdministrator && !Within(PermissionNames.Expand(requested), await _backOfficeContext.GetPermissions()))
        {
            return Escalation;
        }

        return null;
    }

    private async Task<string> CheckName(string name, long? exceptId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "Nhập tên vai trò.";
        }

        var normalized = _roleManager.NormalizeKey(name.Trim());
        // Role names are unique across every scope (Identity looks roles up by name).
        return await _dbContext.Set<Role>().AnyAsync(x => x.NormalizedName == normalized && x.Id != exceptId) ? DuplicateName : null;
    }

    private async Task SyncPermissions(long roleId, IList<string> requested)
    {
        var wanted = requested.Distinct(StringComparer.Ordinal).ToHashSet(StringComparer.Ordinal);
        var claims = _dbContext.Set<IdentityRoleClaim<long>>();
        var existing = await claims.Where(x => x.RoleId == roleId && x.ClaimType == PermissionNames.ClaimType).ToListAsync();
        claims.RemoveRange(existing.Where(x => !wanted.Contains(x.ClaimValue)));
        claims.AddRange(wanted.Where(name => existing.All(x => x.ClaimValue != name))
            .Select(name => new IdentityRoleClaim<long> { RoleId = roleId, ClaimType = PermissionNames.ClaimType, ClaimValue = name }));
        await _dbContext.SaveChangesAsync();
        _permissions.Invalidate();
    }

    /// <summary>Stored permissions still declared by a module, expanded.</summary>
    private HashSet<string> Known(IEnumerable<string> stored) => PermissionNames.Expand((stored ?? []).Where(_permissions.IsKnown));

    private static bool Within(IEnumerable<string> granted, IReadOnlySet<string> mine) => granted.All(mine.Contains);

    private static string Clean(string text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
