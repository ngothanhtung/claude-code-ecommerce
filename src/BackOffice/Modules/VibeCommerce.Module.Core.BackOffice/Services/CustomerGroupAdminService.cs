using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.BackOffice.Services;

public interface ICustomerGroupAdminService
{
    SmartTableResult<CustomerGroupListItem> GetGrid(SmartTableParam param);

    Task<IList<Option<long>>> GetAll();

    Task<CustomerGroupForm> Get(long id);

    Task<long> Create(CustomerGroupForm model);

    Task<Result> Update(long id, CustomerGroupForm model);

    /// <summary>Soft-deletes the group.</summary>
    Task<Result> Delete(long id);
}

public class CustomerGroupAdminService(IRepository<CustomerGroup> customerGroupRepository) : ICustomerGroupAdminService
{
    private readonly IRepository<CustomerGroup> _customerGroupRepository = customerGroupRepository;

    public SmartTableResult<CustomerGroupListItem> GetGrid(SmartTableParam param)
    {
        var query = _customerGroupRepository.Query().Where(x => !x.IsDeleted);
        var search = param.ReadFilter<CustomerGroupGridSearch>();
        if (!string.IsNullOrWhiteSpace(search.Name))
        {
            query = query.WhereContainsText(x => x.Name, search.Name);
        }

        if (search.CreatedOn?.Before is { } before)
        {
            query = query.Where(x => x.CreatedOn <= before);
        }

        if (search.CreatedOn?.After is { } after)
        {
            query = query.Where(x => x.CreatedOn >= after);
        }

        return query.ToSmartTableResult(param, x => new CustomerGroupListItem(x.Id, x.Name, x.Description, x.IsActive, x.CreatedOn));
    }

    public async Task<IList<Option<long>>> GetAll() =>
        await _customerGroupRepository.Query().Select(x => new Option<long>(x.Id, x.Name)).ToListAsync();

    public Task<CustomerGroupForm> Get(long id) =>
        _customerGroupRepository.Query().Where(x => x.Id == id)
            .Select(x => new CustomerGroupForm { Id = x.Id, Name = x.Name, Description = x.Description, IsActive = x.IsActive })
            .FirstOrDefaultAsync();

    public async Task<long> Create(CustomerGroupForm model)
    {
        var customerGroup = new CustomerGroup { Name = model.Name, Description = model.Description, IsActive = model.IsActive };
        _customerGroupRepository.Add(customerGroup);
        await _customerGroupRepository.SaveChangesAsync();
        return customerGroup.Id;
    }

    public async Task<Result> Update(long id, CustomerGroupForm model)
    {
        var customerGroup = await _customerGroupRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (customerGroup == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        customerGroup.Name = model.Name;
        customerGroup.Description = model.Description;
        customerGroup.IsActive = model.IsActive;
        customerGroup.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _customerGroupRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> Delete(long id)
    {
        var customerGroup = await _customerGroupRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (customerGroup == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        customerGroup.IsDeleted = true;
        await _customerGroupRepository.SaveChangesAsync();
        return Result.Ok();
    }
}
