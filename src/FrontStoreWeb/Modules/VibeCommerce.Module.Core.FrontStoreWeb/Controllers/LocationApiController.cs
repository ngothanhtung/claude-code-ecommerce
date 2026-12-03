using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.FrontStoreWeb.Controllers;

/// <summary>Address pickers used by the checkout and "my addresses" pages.</summary>
[ApiController]
public class LocationApiController(
    IRepositoryWithTypedId<Country, string> countryRepository,
    IRepository<StateOrProvince> stateOrProvinceRepository,
    IRepository<District> districtRepository) : ControllerBase
{
    private readonly IRepositoryWithTypedId<Country, string> _countryRepository = countryRepository;
    private readonly IRepository<StateOrProvince> _stateOrProvinceRepository = stateOrProvinceRepository;
    private readonly IRepository<District> _districtRepository = districtRepository;

    /// <summary>
    /// A country's states/provinces and which address fields it uses (district, city, zip code); the address
    /// forms (address-form.js) reload their pickers and show/hide those fields from it.
    /// </summary>
    [HttpGet("/api/countries/{countryId}/address-settings")]
    public async Task<IActionResult> GetAddressSettings(string countryId)
    {
        var country = await _countryRepository.Query().FirstOrDefaultAsync(x => x.Id == countryId);
        if (country == null)
        {
            return NotFound();
        }

        var statesOrProvinces = await _stateOrProvinceRepository.Query()
            .Where(x => x.CountryId == countryId)
            .OrderBy(x => x.Name)
            .Select(x => new { x.Id, x.Name })
            .ToListAsync();

        return Ok(new
        {
            StatesOrProvinces = statesOrProvinces,
            country.IsDistrictEnabled,
            country.IsCityEnabled,
            country.IsZipCodeEnabled
        });
    }

    [HttpGet("/api/countries/{countryId}/states-provinces")]
    public async Task<IActionResult> GetStatesOrProvinces(string countryId) =>
        Ok(await _stateOrProvinceRepository.Query()
            .Where(x => x.CountryId == countryId)
            .OrderBy(x => x.Name)
            .Select(x => new { x.Id, x.Name })
            .ToListAsync());

    [HttpGet("/api/states-provinces/{stateOrProvinceId}/districts")]
    public async Task<IActionResult> GetDistricts(long stateOrProvinceId) =>
        Ok(await _districtRepository.Query()
            .Where(x => x.StateOrProvinceId == stateOrProvinceId)
            .OrderBy(x => x.Name)
            .Select(x => new { x.Id, x.Name })
            .ToListAsync());
}
