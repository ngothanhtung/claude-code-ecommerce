using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Vendors.BackOffice.ViewModels;
using VibeCommerce.Module.Vendors.Services;

namespace VibeCommerce.Module.Vendors.BackOffice.Services;

public interface IVendorAdminService
{
    SmartTableResult<VendorGridItem> GetGrid(SmartTableParam param);

    Task<IList<VendorOption>> GetAll();

    /// <summary>The vendor as an edit form (with its managers), or null.</summary>
    Task<VendorForm> Get(long id);

    /// <summary>Creates the vendor and returns its id.</summary>
    Task<long> Create(VendorForm model);

    Task<Result> Update(long id, VendorForm model);

    Task<Result> Delete(long id);
}

public class VendorAdminService(IRepository<Vendor> vendorRepository, IVendorService vendorService) : IVendorAdminService
{
    private readonly IRepository<Vendor> _vendorRepository = vendorRepository;
    private readonly IVendorService _vendorService = vendorService;

    public SmartTableResult<VendorGridItem> GetGrid(SmartTableParam param)
    {
        var query = _vendorRepository.Query().Where(x => !x.IsDeleted);

        var search = param.ReadFilter<VendorGridSearch>();
        if (!string.IsNullOrWhiteSpace(search.Email))
        {
            query = query.WhereContainsText(x => x.Email, search.Email);
        }

        if (search.CreatedOn?.Before is { } before)
        {
            query = query.Where(x => x.CreatedOn <= before);
        }

        if (search.CreatedOn?.After is { } after)
        {
            query = query.Where(x => x.CreatedOn >= after);
        }

        return query.ToSmartTableResult(param, x => new VendorGridItem(x.Id, x.Name, x.Email, x.IsActive, x.Slug, x.CreatedOn));
    }

    public async Task<IList<VendorOption>> GetAll() =>
        await _vendorRepository.Query().Select(x => new VendorOption(x.Id, x.Name, x.Slug)).ToListAsync();

    public async Task<VendorForm> Get(long id)
    {
        var vendor = await _vendorRepository.Query().Include(x => x.Users).FirstOrDefaultAsync(x => x.Id == id);
        return vendor == null ? null : new VendorForm
        {
            Id = vendor.Id,
            Name = vendor.Name,
            Slug = vendor.Slug,
            Email = vendor.Email,
            Description = vendor.Description,
            IsActive = vendor.IsActive,
            Managers = [.. vendor.Users.Select(x => new VendorManager { UserId = x.Id, Email = x.Email })]
        };
    }

    public async Task<long> Create(VendorForm model)
    {
        var vendor = new Vendor
        {
            Name = model.Name,
            Slug = model.Slug,
            Email = model.Email,
            Description = model.Description,
            IsActive = model.IsActive
        };

        await _vendorService.Create(vendor);
        return vendor.Id;
    }

    public async Task<Result> Update(long id, VendorForm model)
    {
        var vendor = await _vendorRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (vendor == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        vendor.Name = model.Name;
        vendor.Slug = model.Slug;
        vendor.Email = model.Email;
        vendor.Description = model.Description;
        vendor.IsActive = model.IsActive;
        vendor.LatestUpdatedOn = DateTimeOffset.UtcNow;

        await _vendorService.Update(vendor);
        return Result.Ok();
    }

    public async Task<Result> Delete(long id)
    {
        var vendor = await _vendorRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (vendor == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        await _vendorService.Delete(vendor);
        return Result.Ok();
    }
}
