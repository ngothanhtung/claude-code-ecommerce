using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.Services;

/// <summary>Error codes of <see cref="ILocationValidator"/> (also the Store API's 422 codes).</summary>
public static class LocationErrors
{
    public const string CountryNotShippable = "country-not-shippable";

    public const string CountryNotFound = "country-not-found";

    public const string StateNotInCountry = "state-not-in-country";

    public const string DistrictNotInState = "district-not-in-state";

    /// <summary>English message of a code (UI string key for the storefront localizer), or null for other codes.</summary>
    public static string Message(string code) => code switch
    {
        CountryNotShippable => "We do not deliver to this country.",
        CountryNotFound => "Choose a country.",
        StateNotInCountry => "Choose a state or province of the selected country.",
        DistrictNotInState => "Choose a ward / district of the selected state or province.",
        _ => null
    };
}

/// <summary>
/// Checks the country / state / district of an address before it is saved, so a wrong id is a validation error
/// (the database would refuse it with a foreign key error).
/// </summary>
public interface ILocationValidator
{
    /// <summary>Null when the country exists (and ships, if <paramref name="shipping"/>), the state is in it and the optional district is in the state; else a <see cref="LocationErrors"/> code.</summary>
    Task<string> Check(string countryId, long stateOrProvinceId, long? districtId, bool shipping = true);
}

public class LocationValidator(
    IRepositoryWithTypedId<Country, string> countryRepository,
    IRepository<StateOrProvince> stateRepository,
    IRepository<District> districtRepository) : ILocationValidator
{
    private readonly IRepositoryWithTypedId<Country, string> _countryRepository = countryRepository;
    private readonly IRepository<StateOrProvince> _stateRepository = stateRepository;
    private readonly IRepository<District> _districtRepository = districtRepository;

    public async Task<string> Check(string countryId, long stateOrProvinceId, long? districtId, bool shipping = true)
    {
        if (string.IsNullOrWhiteSpace(countryId))
        {
            return LocationErrors.CountryNotFound;
        }

        var country = await _countryRepository.Query().Where(x => x.Id == countryId).Select(x => new { x.IsShippingEnabled }).FirstOrDefaultAsync();
        if (country == null)
        {
            return LocationErrors.CountryNotFound;
        }

        if (shipping && !country.IsShippingEnabled)
        {
            return LocationErrors.CountryNotShippable;
        }

        if (!await _stateRepository.Query().AnyAsync(x => x.Id == stateOrProvinceId && x.CountryId == countryId))
        {
            return LocationErrors.StateNotInCountry;
        }

        if (districtId.HasValue && !await _districtRepository.Query().AnyAsync(x => x.Id == districtId.Value && x.StateOrProvinceId == stateOrProvinceId))
        {
            return LocationErrors.DistrictNotInState;
        }

        return null;
    }
}
