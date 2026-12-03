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

/// <summary>Countries, states/provinces and districts.</summary>
public interface ILocationAdminService
{
    Task<IList<Option<string>>> GetCountries(bool? shippingEnabled);

    SmartTableResult<CountryListItem> GetCountryGrid(SmartTableParam param);

    Task<CountryForm> GetCountry(string id);

    Task<string> CreateCountry(CountryForm model);

    Task<Result> UpdateCountry(string id, CountryForm model);

    /// <summary>Fails while the country is referenced (addresses, states…).</summary>
    Task<Result> DeleteCountry(string id);

    Task<IList<Option<long>>> GetStatesOrProvinces(string countryId = null);

    SmartTableResult<StateOrProvinceListItem> GetStateOrProvinceGrid(string countryId, SmartTableParam param);

    Task<StateOrProvinceForm> GetStateOrProvince(long id);

    /// <summary>Fails with not-found when the country does not exist.</summary>
    Task<Result<long>> CreateStateOrProvince(StateOrProvinceForm model);

    Task<Result> UpdateStateOrProvince(long id, StateOrProvinceForm model);

    Task<Result> DeleteStateOrProvince(long id);

    Task<IList<Option<long>>> GetDistricts(long stateOrProvinceId);
}

public class LocationAdminService(
    IRepositoryWithTypedId<Country, string> countryRepository,
    IRepository<StateOrProvince> stateOrProvinceRepository,
    IRepository<District> districtRepository) : ILocationAdminService
{
    private readonly IRepositoryWithTypedId<Country, string> _countryRepository = countryRepository;
    private readonly IRepository<StateOrProvince> _stateOrProvinceRepository = stateOrProvinceRepository;
    private readonly IRepository<District> _districtRepository = districtRepository;

    public async Task<IList<Option<string>>> GetCountries(bool? shippingEnabled)
    {
        var query = _countryRepository.Query();
        if (shippingEnabled.HasValue)
        {
            query = query.Where(x => x.IsShippingEnabled == shippingEnabled.Value);
        }

        return await query.OrderBy(x => x.Name).Select(x => new Option<string>(x.Id, x.Name)).ToListAsync();
    }

    public SmartTableResult<CountryListItem> GetCountryGrid(SmartTableParam param)
    {
        var query = _countryRepository.Query();
        var search = param.ReadFilter<NameGridSearch>();
        if (!string.IsNullOrWhiteSpace(search.Name))
        {
            query = query.WhereContainsText(x => x.Name, search.Name);
        }

        return query.ToSmartTableResult(param,
            c => new CountryListItem(c.Id, c.Name, c.Code3, c.IsShippingEnabled, c.IsBillingEnabled, c.IsCityEnabled, c.IsZipCodeEnabled, c.IsDistrictEnabled));
    }

    public Task<CountryForm> GetCountry(string id) =>
        _countryRepository.Query().Where(x => x.Id == id).Select(x => new CountryForm
        {
            Id = x.Id,
            Name = x.Name,
            Code3 = x.Code3,
            IsBillingEnabled = x.IsBillingEnabled,
            IsShippingEnabled = x.IsShippingEnabled,
            IsCityEnabled = x.IsCityEnabled,
            IsZipCodeEnabled = x.IsZipCodeEnabled,
            IsDistrictEnabled = x.IsDistrictEnabled
        }).FirstOrDefaultAsync();

    public async Task<string> CreateCountry(CountryForm model)
    {
        var country = new Country(model.Id);
        Apply(model, country);
        _countryRepository.Add(country);
        await _countryRepository.SaveChangesAsync();
        return country.Id;
    }

    public async Task<Result> UpdateCountry(string id, CountryForm model)
    {
        var country = await _countryRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (country == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        Apply(model, country);
        await _countryRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> DeleteCountry(string id)
    {
        var country = await _countryRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (country == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        try
        {
            _countryRepository.Remove(country);
            await _countryRepository.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Result.Fail($"The country {country.Name} can't not be deleted because it is referenced by other tables");
        }

        return Result.Ok();
    }

    public async Task<IList<Option<long>>> GetStatesOrProvinces(string countryId = null)
    {
        var query = _stateOrProvinceRepository.Query();
        if (countryId != null)
        {
            query = query.Where(x => x.CountryId == countryId);
        }

        return await query.OrderBy(x => x.Name).Select(x => new Option<long>(x.Id, x.Name)).ToListAsync();
    }

    public SmartTableResult<StateOrProvinceListItem> GetStateOrProvinceGrid(string countryId, SmartTableParam param)
    {
        var query = _stateOrProvinceRepository.Query().Where(sp => sp.CountryId == countryId);
        var search = param.ReadFilter<NameGridSearch>();
        if (!string.IsNullOrWhiteSpace(search.Name))
        {
            query = query.WhereContainsText(x => x.Name, search.Name);
        }

        return query.ToSmartTableResult(param, sp => new StateOrProvinceListItem(sp.Id, sp.Name, sp.Code, sp.CountryId));
    }

    public Task<StateOrProvinceForm> GetStateOrProvince(long id) =>
        _stateOrProvinceRepository.Query().Where(x => x.Id == id).Select(x => new StateOrProvinceForm
        {
            Id = x.Id,
            Name = x.Name,
            Code = x.Code,
            CountryId = x.CountryId,
            Type = x.Type
        }).FirstOrDefaultAsync();

    public async Task<Result<long>> CreateStateOrProvince(StateOrProvinceForm model)
    {
        var country = await _countryRepository.Query().FirstOrDefaultAsync(x => x.Id == model.CountryId);
        if (country == null)
        {
            return Result.Fail<long>(ResultErrors.NotFound);
        }

        var stateOrProvince = new StateOrProvince { Name = model.Name, Code = model.Code, CountryId = country.Id, Country = country, Type = model.Type };
        _stateOrProvinceRepository.Add(stateOrProvince);
        await _stateOrProvinceRepository.SaveChangesAsync();
        return Result.Ok(stateOrProvince.Id);
    }

    public async Task<Result> UpdateStateOrProvince(long id, StateOrProvinceForm model)
    {
        var stateOrProvince = await _stateOrProvinceRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (stateOrProvince == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        stateOrProvince.Name = model.Name;
        stateOrProvince.Code = model.Code;
        stateOrProvince.Type = model.Type;
        await _stateOrProvinceRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> DeleteStateOrProvince(long id)
    {
        var stateOrProvince = await _stateOrProvinceRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (stateOrProvince == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        try
        {
            _stateOrProvinceRepository.Remove(stateOrProvince);
            await _stateOrProvinceRepository.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Result.Fail($"The state or province {stateOrProvince.Name} can't not be deleted because it is referenced by other tables");
        }

        return Result.Ok();
    }

    public async Task<IList<Option<long>>> GetDistricts(long stateOrProvinceId) =>
        await _districtRepository.Query()
            .Where(x => x.StateOrProvinceId == stateOrProvinceId)
            .OrderBy(x => x.Name)
            .Select(x => new Option<long>(x.Id, x.Name))
            .ToListAsync();

    private static void Apply(CountryForm model, Country country)
    {
        country.Name = model.Name;
        country.Code3 = model.Code3;
        country.IsShippingEnabled = model.IsShippingEnabled;
        country.IsBillingEnabled = model.IsBillingEnabled;
        country.IsCityEnabled = model.IsCityEnabled;
        country.IsZipCodeEnabled = model.IsZipCodeEnabled;
        country.IsDistrictEnabled = model.IsDistrictEnabled;
    }
}
