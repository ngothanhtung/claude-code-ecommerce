using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Shipments.BackOffice.ViewModels;
using VibeCommerce.Module.Shipments.Models;
using VibeCommerce.Module.Shipments.Services;

namespace VibeCommerce.Module.Shipments.BackOffice.Services;

/// <summary>
/// The store's own delivery people (<see cref="AccountType.Shipper"/>): they sign in to the shipper portal (<c>/shipper</c> on
/// the storefront) and see only the manual shipments assigned to them. Accounts go through <see cref="IPortalAccountAdminService"/>;
/// this adds their delivery figures and keeps a shipper with open shipments from being locked or deleted.
/// </summary>
public interface IShipperAdminService
{
    Task<SmartTableResult<ShipperListItem>> GetGrid(SmartTableParam param);

    /// <summary>Active shippers for the shipment dialogs, fewest open shipments first.</summary>
    Task<IList<ShipperOption>> GetOptions();

    Task<PortalAccountForm> Get(long id);

    Task<Result<StaffCreated>> Create(PortalAccountForm model);

    Task<Result> Update(long id, PortalAccountForm model);

    Task<Result> Delete(long id);

    Task<Result> SignOutEverywhere(long id);

    Task<Result> SendPasswordReset(long id);
}

public class ShipperAdminService(IRepository<User> userRepository, IRepository<Shipment> shipmentRepository, IPortalAccountAdminService accounts)
    : IShipperAdminService
{
    public const string HasOpenShipments = "Người giao hàng đang có vận đơn chưa xong: giao lại các vận đơn đó cho người khác trước.";

    private readonly IRepository<User> _userRepository = userRepository;
    private readonly IRepository<Shipment> _shipmentRepository = shipmentRepository;
    private readonly IPortalAccountAdminService _accounts = accounts;

    private static readonly ShipmentStatus[] FinalStatuses = [ShipmentStatus.Delivered, ShipmentStatus.Returned, ShipmentStatus.Cancelled];

    private IQueryable<User> Shippers() => _userRepository.Query().Where(x => x.AccountType == AccountType.Shipper && !x.IsDeleted);

    public Task<SmartTableResult<ShipperListItem>> GetGrid(SmartTableParam param)
    {
        var query = Shippers();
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

        var shipments = _shipmentRepository.Query();
        var since = DateTimeOffset.UtcNow.AddDays(-30);
        return Task.FromResult(query.ToSmartTableResult(param, x => new ShipperListItem(x.Id, x.Email, x.FullName, x.PhoneNumber, x.IsActive, x.CreatedOn,
            x.LastSignedInOn, x.PasswordHash == null,
            shipments.Count(s => s.ShipperId == x.Id && !FinalStatuses.Contains(s.Status)),
            shipments.Count(s => s.ShipperId == x.Id && s.Status == ShipmentStatus.Delivered && s.DeliveredOn >= since),
            shipments.Count(s => s.ShipperId == x.Id && s.Status == ShipmentStatus.Delivered && s.CodAmount > 0 && s.CodTransferredOn == null),
            shipments.Where(s => s.ShipperId == x.Id && s.Status == ShipmentStatus.Delivered && s.CodAmount > 0 && s.CodTransferredOn == null)
                .Sum(s => (decimal?)s.CodAmount) ?? 0)));
    }

    public async Task<IList<ShipperOption>> GetOptions()
    {
        var shipments = _shipmentRepository.Query();
        // Least busy first; EF cannot sort by a record built in the projection, so sort on the raw columns.
        var rows = await Shippers().Where(x => x.IsActive)
            .Select(x => new { x.Id, x.FullName, x.PhoneNumber, Open = shipments.Count(s => s.ShipperId == x.Id && !FinalStatuses.Contains(s.Status)) })
            .OrderBy(x => x.Open).ThenBy(x => x.FullName)
            .ToListAsync();
        return [.. rows.Select(x => new ShipperOption(x.Id, x.FullName, x.PhoneNumber, x.Open))];
    }

    public Task<PortalAccountForm> Get(long id) => _accounts.Get(AccountType.Shipper, id);

    public Task<Result<StaffCreated>> Create(PortalAccountForm model) => _accounts.Create(AccountType.Shipper, model);

    public async Task<Result> Update(long id, PortalAccountForm model)
    {
        if (!model.IsActive && await Shippers().AnyAsync(x => x.Id == id && x.IsActive) && await HasOpen(id))
        {
            return Result.Fail(HasOpenShipments);
        }

        return await _accounts.Update(AccountType.Shipper, id, model);
    }

    public async Task<Result> Delete(long id) =>
        await HasOpen(id) ? Result.Fail(HasOpenShipments) : await _accounts.Delete(AccountType.Shipper, id);

    public Task<Result> SignOutEverywhere(long id) => _accounts.SignOutEverywhere(AccountType.Shipper, id);

    public Task<Result> SendPasswordReset(long id) => _accounts.SendPasswordReset(AccountType.Shipper, id);

    private Task<bool> HasOpen(long shipperId) =>
        _shipmentRepository.Query().AnyAsync(x => x.ShipperId == shipperId && !FinalStatuses.Contains(x.Status));
}
