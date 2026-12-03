using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.FrontStoreApi.Controllers
{
    /// <summary>Countries, states/provinces and districts for address forms.</summary>
    [Route(Prefix)]
    public class LocationApiController : StoreApiControllerBase
    {
        private readonly IRepositoryWithTypedId<Country, string> _countryRepository;
        private readonly IRepository<StateOrProvince> _stateOrProvinceRepository;
        private readonly IRepository<District> _districtRepository;

        public LocationApiController(IRepositoryWithTypedId<Country, string> countryRepository, IRepository<StateOrProvince> stateOrProvinceRepository, IRepository<District> districtRepository)
        {
            _countryRepository = countryRepository;
            _stateOrProvinceRepository = stateOrProvinceRepository;
            _districtRepository = districtRepository;
        }

        /// <summary>Countries that can be shipped to.</summary>
        [HttpGet("countries")]
        public async Task<IActionResult> Countries() =>
            Ok(await _countryRepository.Query()
                .Where(x => x.IsShippingEnabled)
                .OrderBy(x => x.Name)
                .Select(x => new { x.Id, x.Name, x.IsDistrictEnabled, x.IsCityEnabled, x.IsZipCodeEnabled })
                .ToListAsync());

        [HttpGet("countries/{countryId}/states-provinces")]
        public async Task<IActionResult> StatesOrProvinces(string countryId) =>
            Ok(await _stateOrProvinceRepository.Query()
                .Where(x => x.CountryId == countryId)
                .OrderBy(x => x.Name)
                .Select(x => new { x.Id, x.Name })
                .ToListAsync());

        [HttpGet("states-provinces/{stateOrProvinceId}/districts")]
        public async Task<IActionResult> Districts(long stateOrProvinceId) =>
            Ok(await _districtRepository.Query()
                .Where(x => x.StateOrProvinceId == stateOrProvinceId)
                .OrderBy(x => x.Name)
                .Select(x => new { x.Id, x.Name })
                .ToListAsync());
    }
}
