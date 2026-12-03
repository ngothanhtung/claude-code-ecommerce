using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Core.FrontStore.Services;

namespace VibeCommerce.Module.Core.FrontStoreApi.Controllers
{
    /// <summary>
    /// The signed-in shopper's address book (pick one at checkout with its id). Countries, provinces and districts
    /// come from GET countries…; 422 codes: address-invalid, country-not-shippable, state-not-in-country,
    /// district-not-in-state. The first address becomes the default shipping address.
    /// </summary>
    [Authorize]
    [Route(Prefix + "/me/addresses")]
    public class AddressesApiController : StoreApiControllerBase
    {
        private readonly IRepository<UserAddress> _userAddressRepository;
        private readonly IWorkContext _workContext;
        private readonly ICustomerAccountService _customerAccountService;

        public AddressesApiController(IRepository<UserAddress> userAddressRepository, IWorkContext workContext, ICustomerAccountService customerAccountService)
        {
            _userAddressRepository = userAddressRepository;
            _workContext = workContext;
            _customerAccountService = customerAccountService;
        }

        [HttpGet]
        public async Task<IActionResult> List()
        {
            var user = await _workContext.GetCurrentUser();
            var addresses = await _userAddressRepository.Query()
                .Where(x => x.UserId == user.Id)
                .OrderByDescending(x => x.LastUsedOn).ThenByDescending(x => x.Id)
                .Select(x => new
                {
                    x.Id,
                    Type = x.AddressType.ToString(),
                    IsDefaultShipping = user.DefaultShippingAddressId == x.Id,
                    x.Address.ContactName,
                    x.Address.Phone,
                    x.Address.AddressLine1,
                    x.Address.AddressLine2,
                    x.Address.City,
                    x.Address.ZipCode,
                    x.Address.DistrictId,
                    DistrictName = x.Address.District == null ? null : x.Address.District.Name,
                    x.Address.StateOrProvinceId,
                    StateOrProvinceName = x.Address.StateOrProvince.Name,
                    x.Address.CountryId,
                    CountryName = x.Address.Country.Name
                })
                .ToListAsync();
            return Ok(addresses);
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> Create(AddressInput request)
        {
            var user = await _workContext.GetCurrentUser();
            var saved = await _customerAccountService.SaveAddress(user, null, request);
            return saved.Success ? Created($"/{Prefix}/me/addresses", new { saved.Value.Id }) : Failure(saved.Error);
        }

        [HttpPut("{id:long}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> Update(long id, AddressInput request)
        {
            var user = await _workContext.GetCurrentUser();
            var saved = await _customerAccountService.SaveAddress(user, id, request);
            return saved.Success ? NoContent() : saved.Error == "address-not-found" ? NotFound() : Failure(saved.Error);
        }

        /// <summary>Makes it the default shipping address (preselected at checkout).</summary>
        [HttpPost("{id:long}/default")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> SetDefault(long id)
        {
            var user = await _workContext.GetCurrentUser();
            var result = await _customerAccountService.SetDefaultShippingAddress(user, id);
            return result.Success ? NoContent() : NotFound();
        }

        [HttpDelete("{id:long}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(long id)
        {
            var user = await _workContext.GetCurrentUser();
            var result = await _customerAccountService.DeleteAddress(user, id);
            return result.Success ? NoContent() : NotFound();
        }
    }
}
