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
/// Accounts of the storefront portals: vendor users (<see cref="AccountType.Vendor"/>, role <c>vendor</c>, tied to one
/// <see cref="Vendor"/>) and shippers (<see cref="AccountType.Shipper"/>, role <c>shipper</c>). Every call names the type
/// and only ever finds accounts of that type, so a vendor endpoint cannot touch a shipper, a customer or a staff account.
/// The vendor and shipper screens of the admin build on it (Vendors.BackOffice, Shipments.BackOffice).
/// </summary>
public interface IPortalAccountAdminService
{
    /// <summary>Accounts of the type (vendor accounts optionally of one vendor) as a grid.</summary>
    Task<SmartTableResult<PortalAccountItem>> GetGrid(AccountType type, SmartTableParam param, long? vendorId = null);

    /// <summary>Accounts of one vendor, newest first.</summary>
    Task<IList<PortalAccountItem>> GetVendorAccounts(long vendorId);

    Task<PortalAccountForm> Get(AccountType type, long id);

    Task<Result<StaffCreated>> Create(AccountType type, PortalAccountForm model);

    Task<Result> Update(AccountType type, long id, PortalAccountForm model);

    /// <summary>Soft-deletes the account (the email stays taken) and ends its sessions.</summary>
    Task<Result> Delete(AccountType type, long id);

    /// <summary>Ends every session of the account (new security stamp).</summary>
    Task<Result> SignOutEverywhere(AccountType type, long id);

    /// <summary>Emails a link to the portal's reset page (the invitation again when no password was ever set).</summary>
    Task<Result> SendPasswordReset(AccountType type, long id);
}

public class PortalAccountAdminService(IRepository<User> userRepository, IRepository<Vendor> vendorRepository, UserManager<User> userManager,
    IPortalAccountEmailService accountEmails) : IPortalAccountAdminService
{
    /// <summary>Seeded roles of the portal accounts (<c>CoreSeedData</c>).</summary>
    public const long VendorRoleId = 4;
    public const long ShipperRoleId = 5;

    public const string NotPortalType = "Loại tài khoản không hợp lệ.";
    public const string VendorRequired = "Chọn người bán cho tài khoản.";

    private readonly IRepository<User> _userRepository = userRepository;
    private readonly IRepository<Vendor> _vendorRepository = vendorRepository;
    private readonly UserManager<User> _userManager = userManager;
    private readonly IPortalAccountEmailService _accountEmails = accountEmails;

    public static bool IsPortalType(AccountType type) => type is AccountType.Vendor or AccountType.Shipper;

    private IQueryable<User> Accounts(AccountType type) => _userRepository.Query().Where(x => x.AccountType == type && !x.IsDeleted);

    public Task<SmartTableResult<PortalAccountItem>> GetGrid(AccountType type, SmartTableParam param, long? vendorId = null)
    {
        if (!IsPortalType(type))
        {
            return Task.FromResult(new SmartTableResult<PortalAccountItem> { Items = [] });
        }

        var query = Accounts(type);
        if (vendorId != null)
        {
            query = query.Where(x => x.VendorId == vendorId);
        }

        var filter = param.ReadFilter<PortalAccountGridFilter>();
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            var byName = query.WhereContainsText(x => x.FullName, term).Select(x => x.Id);
            var byEmail = query.WhereContainsText(x => x.Email, term).Select(x => x.Id);
            query = query.Where(x => byName.Contains(x.Id) || byEmail.Contains(x.Id) || x.PhoneNumber == term);
        }

        if (filter.Status.Contains("active") != filter.Status.Contains("inactive"))
        {
            var active = filter.Status.Contains("active");
            query = query.Where(x => x.IsActive == active);
        }

        var vendors = _vendorRepository.Query();
        return Task.FromResult(query.ToSmartTableResult(param, x => new PortalAccountItem(x.Id, x.Email, x.FullName, x.PhoneNumber, x.IsActive, x.CreatedOn,
            x.LastSignedInOn, x.PasswordHash == null, x.VendorId, vendors.Where(v => v.Id == x.VendorId).Select(v => v.Name).FirstOrDefault())));
    }

    public async Task<IList<PortalAccountItem>> GetVendorAccounts(long vendorId)
    {
        var name = await _vendorRepository.Query().Where(x => x.Id == vendorId).Select(x => x.Name).FirstOrDefaultAsync();
        return await Accounts(AccountType.Vendor).Where(x => x.VendorId == vendorId).OrderByDescending(x => x.Id)
            .Select(x => new PortalAccountItem(x.Id, x.Email, x.FullName, x.PhoneNumber, x.IsActive, x.CreatedOn, x.LastSignedInOn, x.PasswordHash == null,
                x.VendorId, name))
            .ToListAsync();
    }

    public async Task<PortalAccountForm> Get(AccountType type, long id)
    {
        if (!IsPortalType(type))
        {
            return null;
        }

        var user = await Accounts(type).FirstOrDefaultAsync(x => x.Id == id);
        return user == null ? null : new PortalAccountForm
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            IsActive = user.IsActive,
            VendorId = user.VendorId,
            LastSignedInOn = user.LastSignedInOn,
            IsPendingInvite = user.PasswordHash == null,
            CreatedOn = user.CreatedOn
        };
    }

    public async Task<Result<StaffCreated>> Create(AccountType type, PortalAccountForm model)
    {
        if (!IsPortalType(type))
        {
            return Result.Fail<StaffCreated>(NotPortalType);
        }

        if (string.IsNullOrEmpty(model.Password) && !model.SendInvite)
        {
            return Result.Fail<StaffCreated>("Nhập mật khẩu cho tài khoản mới hoặc chọn gửi lời mời qua email.");
        }

        var vendorId = type == AccountType.Vendor ? model.VendorId : null;
        if (type == AccountType.Vendor && await CheckVendor(vendorId) is { } vendorError)
        {
            return Result.Fail<StaffCreated>(vendorError);
        }

        var user = new User
        {
            AccountType = type,
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            FullName = model.FullName.Trim(),
            PhoneNumber = Clean(model.PhoneNumber),
            IsActive = model.IsActive,
            VendorId = vendorId,
            // Wrong passwords lock the account for a while, like staff accounts (portal sign-ins count failures).
            LockoutEnabled = true
        };
        user.Roles.Add(new UserRole { RoleId = type == AccountType.Vendor ? VendorRoleId : ShipperRoleId, User = user });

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

    public async Task<Result> Update(AccountType type, long id, PortalAccountForm model)
    {
        if (!IsPortalType(type))
        {
            return Result.Fail(NotPortalType);
        }

        var user = await Accounts(type).FirstOrDefaultAsync(x => x.Id == id);
        if (user == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        var vendorId = type == AccountType.Vendor ? model.VendorId : null;
        if (type == AccountType.Vendor && vendorId != user.VendorId && await CheckVendor(vendorId) is { } vendorError)
        {
            return Result.Fail(vendorError);
        }

        // Moving to another vendor or locking the account ends its sessions: it must not keep seeing the old vendor's data.
        var endSessions = (user.IsActive && !model.IsActive) || vendorId != user.VendorId || !string.Equals(user.Email, model.Email.Trim(), StringComparison.OrdinalIgnoreCase);

        user.Email = model.Email.Trim();
        user.UserName = user.Email;
        user.FullName = model.FullName.Trim();
        user.PhoneNumber = Clean(model.PhoneNumber);
        user.IsActive = model.IsActive;
        user.VendorId = vendorId;
        user.LatestUpdatedOn = DateTimeOffset.UtcNow;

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

        if (endSessions)
        {
            await _userManager.UpdateSecurityStampAsync(user);
        }

        return Result.Ok();
    }

    public async Task<Result> Delete(AccountType type, long id)
    {
        var user = IsPortalType(type) ? await Accounts(type).FirstOrDefaultAsync(x => x.Id == id) : null;
        if (user == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        user.IsDeleted = true;
        user.IsActive = false;
        user.LockoutEnabled = true;
        user.LockoutEnd = DateTimeOffset.UtcNow.AddYears(200);
        var result = await _userManager.UpdateSecurityStampAsync(user);
        return result.Succeeded ? Result.Ok() : Result.Fail(result.Describe());
    }

    public async Task<Result> SignOutEverywhere(AccountType type, long id)
    {
        var user = IsPortalType(type) ? await Accounts(type).FirstOrDefaultAsync(x => x.Id == id) : null;
        if (user == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        var result = await _userManager.UpdateSecurityStampAsync(user);
        return result.Succeeded ? Result.Ok() : Result.Fail(result.Describe());
    }

    public async Task<Result> SendPasswordReset(AccountType type, long id)
    {
        var user = IsPortalType(type) ? await Accounts(type).FirstOrDefaultAsync(x => x.Id == id) : null;
        if (user == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (!user.IsActive)
        {
            return Result.Fail("Tài khoản đang bị khoá, hãy mở khoá trước khi gửi email.");
        }

        return user.PasswordHash == null ? await _accountEmails.SendInvite(user) : await _accountEmails.SendPasswordReset(user);
    }

    private async Task<string> CheckVendor(long? vendorId) =>
        vendorId == null ? VendorRequired
        : await _vendorRepository.Query().AnyAsync(x => x.Id == vendorId && !x.IsDeleted) ? null
        : "Người bán không tồn tại.";

    private static string Clean(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
