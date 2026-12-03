using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Core.ViewModels;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.BackOffice.Controllers
{
    [Area("Core")]
    [Route("api/states-provinces")]
    public class StateOrProvinceApiController : Controller
    {
        private readonly IRepository<StateOrProvince> _stateOrProvinceRepository;
        private readonly IRepositoryWithTypedId<Country, string> _countryRepository;

        public StateOrProvinceApiController(IRepository<StateOrProvince> stateOrProvinceRepository, IRepositoryWithTypedId<Country, string> countryRepository)
        {
            _stateOrProvinceRepository = stateOrProvinceRepository;
            _countryRepository = countryRepository;
        }

        [HttpGet("/api/countries/{countryId}/states-provinces")]
        public async Task<IActionResult> GetStatesOrProvinces(string countryId)
        {
            var statesOrProvinces = await _stateOrProvinceRepository.Query()
                .Where(x => x.CountryId == countryId)
                .OrderBy(x => x.Name)
                .Select(x => new
                {
                    Id = x.Id,
                    Name = x.Name
                })
                .ToListAsync();

            return Ok(statesOrProvinces);
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            var statesOrProvinces = await _stateOrProvinceRepository.Query()
                .OrderBy(x => x.Name)
                .Select(x => new
                {
                    x.Id,
                    x.Name
                })
                .ToListAsync();

            return Ok(statesOrProvinces);
        }

        [HttpPost("grid")]
        public IActionResult List(string countryId, [FromBody] SmartTableParam param)
        {
            var query = _stateOrProvinceRepository.Query().Where(sp => sp.CountryId == countryId);

            {
                var search = param.ReadFilter<StateOrProvinceGridSearch>();
                if (!string.IsNullOrWhiteSpace(search.Name))
                {
                    query = query.WhereContainsText(x => x.Name, search.Name);
                }
            }

            var stateProvinces = query.ToSmartTableResult(
                param,
                 sp => new
                 {
                     sp.Id,
                     sp.Name,
                     sp.Code,
                     sp.CountryId
                 });

            return Json(stateProvinces);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(long id)
        {
            var stateProvince = await _stateOrProvinceRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
            if (stateProvince == null)
            {
                return NotFound();
            }

            var model = new StateOrProvinceForm
            {
                Id = stateProvince.Id,
                Name = stateProvince.Name,
                Code = stateProvince.Code,
                CountryId = stateProvince.CountryId,
                Type = stateProvince.Type
            };

            return Json(model);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> Put(long id, [FromBody] StateOrProvinceForm model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var stateProvince = await _stateOrProvinceRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
            if (stateProvince == null)
            {
                return NotFound();
            }

            stateProvince.Name = model.Name;
            stateProvince.Code = model.Code;
            stateProvince.Type = model.Type;

            await _stateOrProvinceRepository.SaveChangesAsync();
            return Accepted();
        }

        [HttpPost]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> Post([FromBody] StateOrProvinceForm model)
        {
            if (ModelState.IsValid)
            {
                var country = await _countryRepository.Query().FirstOrDefaultAsync(x => x.Id == model.CountryId);
                if (country == null)
                {
                    return NotFound();
                }

                var stateProvince = new StateOrProvince
                {
                    Name = model.Name,
                    Code = model.Code,
                    CountryId = country.Id,
                    Country = country,
                    Type = model.Type
                };
                _stateOrProvinceRepository.Add(stateProvince);
                await _stateOrProvinceRepository.SaveChangesAsync();

                return CreatedAtAction(nameof(Get), new { id = stateProvince.Id }, null);
            }
            return BadRequest(ModelState);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> Delete(long id)
        {
            var stateProvince = await _stateOrProvinceRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
            if (stateProvince == null)
            {
                return NotFound();
            }

            try
            {
                _stateOrProvinceRepository.Remove(stateProvince);
                await _stateOrProvinceRepository.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return BadRequest(new { Error = $"The state or province {stateProvince.Name} can't not be deleted because it is referenced by other tables" });
            }

            return NoContent();
        }

        /// <summary>Filter values of the grid (search.predicateObject).</summary>
        public sealed class StateOrProvinceGridSearch
        {
            public string Name { get; set; }
        }
    }
}
