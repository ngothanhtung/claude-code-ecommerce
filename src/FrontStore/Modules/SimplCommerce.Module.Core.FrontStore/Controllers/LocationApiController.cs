using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SimplCommerce.Infrastructure.Data;
using SimplCommerce.Module.Core.Models;

namespace SimplCommerce.Module.Core.FrontStore.Controllers
{
    /// <summary>Address pickers used by the checkout and "my addresses" pages.</summary>
    [ApiController]
    public class LocationApiController : ControllerBase
    {
        private readonly IRepository<StateOrProvince> _stateOrProvinceRepository;
        private readonly IRepository<District> _districtRepository;

        public LocationApiController(IRepository<StateOrProvince> stateOrProvinceRepository, IRepository<District> districtRepository)
        {
            _stateOrProvinceRepository = stateOrProvinceRepository;
            _districtRepository = districtRepository;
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
}
