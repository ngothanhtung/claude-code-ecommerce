using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Core.FrontStore.Services
{
    /// <summary>An address entered by a shopper.</summary>
    public class AddressInput
    {
        [Required, StringLength(450)]
        public string ContactName { get; set; }

        [Required, StringLength(450)]
        public string Phone { get; set; }

        [Required, StringLength(450)]
        public string AddressLine1 { get; set; }

        [StringLength(450)]
        public string AddressLine2 { get; set; }

        [Required, StringLength(450)]
        public string CountryId { get; set; }

        public long StateOrProvinceId { get; set; }

        public long? DistrictId { get; set; }

        [StringLength(450)]
        public string City { get; set; }

        [StringLength(450)]
        public string ZipCode { get; set; }
    }

    /// <summary>
    /// Shopper account operations shared by the storefront and the headless API: registration, password reset
    /// and the address book.
    /// </summary>
    public interface ICustomerAccountService
    {
        /// <summary>Creates a customer account (role "customer"); the Identity errors on failure.</summary>
        Task<(IdentityResult Result, User User)> Register(string email, string password, string fullName, string phoneNumber = null);

        /// <summary>
        /// Emails a password reset link built by <paramref name="resetLink"/> (email, code). Says nothing when the
        /// email is unknown or belongs to a guest account, so callers must not reveal it either.
        /// </summary>
        Task SendPasswordReset(string email, Func<string, string, string> resetLink);

        /// <summary>Sets a new password with a reset code; failed (InvalidToken) for unknown emails too.</summary>
        Task<IdentityResult> ResetPassword(string email, string code, string newPassword);

        /// <summary>
        /// Adds (<paramref name="id"/> null) or edits one of the shopper's shipping addresses. Errors:
        /// address-not-found, address-invalid, country-not-shippable, state-not-in-country, district-not-in-state.
        /// The first address becomes the default shipping address.
        /// </summary>
        Task<Result<UserAddress>> SaveAddress(User user, long? id, AddressInput input);

        /// <summary>Errors: address-not-found.</summary>
        Task<Result> SetDefaultShippingAddress(User user, long id);

        /// <summary>Errors: address-not-found.</summary>
        Task<Result> DeleteAddress(User user, long id);
    }

    public class CustomerAccountService : ICustomerAccountService
    {
        private readonly UserManager<User> _userManager;
        private readonly IEmailSender _emailSender;
        private readonly IStringLocalizer _localizer;
        private readonly IRepository<UserAddress> _userAddressRepository;
        private readonly IRepositoryWithTypedId<Country, string> _countryRepository;
        private readonly IRepository<StateOrProvince> _stateRepository;
        private readonly IRepository<District> _districtRepository;
        private readonly ILogger<CustomerAccountService> _logger;

        public CustomerAccountService(
            UserManager<User> userManager,
            IEmailSender emailSender,
            IStringLocalizerFactory stringLocalizerFactory,
            IRepository<UserAddress> userAddressRepository,
            IRepositoryWithTypedId<Country, string> countryRepository,
            IRepository<StateOrProvince> stateRepository,
            IRepository<District> districtRepository,
            ILogger<CustomerAccountService> logger)
        {
            _logger = logger;
            _userManager = userManager;
            _emailSender = emailSender;
            _localizer = stringLocalizerFactory.Create(null);
            _userAddressRepository = userAddressRepository;
            _countryRepository = countryRepository;
            _stateRepository = stateRepository;
            _districtRepository = districtRepository;
        }

        public async Task<(IdentityResult Result, User User)> Register(string email, string password, string fullName, string phoneNumber = null)
        {
            var user = new User
            {
                UserName = email.Trim(),
                Email = email.Trim(),
                FullName = fullName.Trim(),
                PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim()
            };
            var result = await _userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                return (result, null);
            }

            await _userManager.AddToRoleAsync(user, "customer");
            return (result, user);
        }

        public async Task SendPasswordReset(string email, Func<string, string, string> resetLink)
        {
            var user = await FindCustomer(email);
            if (user == null)
            {
                return;
            }

            var code = await _userManager.GeneratePasswordResetTokenAsync(user);
            var link = WebUtility.HtmlEncode(resetLink(user.Email, code));
            try
            {
                await _emailSender.SendEmailAsync(user.Email, _localizer["Reset password"],
                    _localizer["Please reset your password by clicking this link: {0}", $"<a href=\"{link}\">{link}</a>"], true);
            }
            catch (Exception ex)
            {
                // Callers answer the same either way (a failure must not reveal that the account exists).
                _logger.LogError(ex, "Could not send the password reset email to user {UserId}", user.Id);
            }
        }

        public async Task<IdentityResult> ResetPassword(string email, string code, string newPassword)
        {
            var user = await FindCustomer(email);
            return user == null
                ? IdentityResult.Failed(_userManager.ErrorDescriber.InvalidToken())
                : await _userManager.ResetPasswordAsync(user, code, newPassword);
        }

        public async Task<Result<UserAddress>> SaveAddress(User user, long? id, AddressInput input)
        {
            if (input == null || !Validator.TryValidateObject(input, new ValidationContext(input), null, true))
            {
                return Result.Fail<UserAddress>("address-invalid");
            }

            var problem = await CheckLocation(input);
            if (problem != null)
            {
                return Result.Fail<UserAddress>(problem);
            }

            UserAddress userAddress;
            if (id.HasValue)
            {
                userAddress = await _userAddressRepository.Query().Include(x => x.Address).FirstOrDefaultAsync(x => x.Id == id.Value && x.UserId == user.Id);
                if (userAddress == null)
                {
                    return Result.Fail<UserAddress>("address-not-found");
                }
            }
            else
            {
                userAddress = new UserAddress { Address = new Address(), AddressType = AddressType.Shipping, UserId = user.Id };
                _userAddressRepository.Add(userAddress);
            }

            var address = userAddress.Address;
            address.ContactName = input.ContactName.Trim();
            address.Phone = input.Phone.Trim();
            address.AddressLine1 = input.AddressLine1.Trim();
            address.AddressLine2 = input.AddressLine2?.Trim();
            address.CountryId = input.CountryId;
            address.StateOrProvinceId = input.StateOrProvinceId;
            address.DistrictId = input.DistrictId;
            address.City = input.City?.Trim();
            address.ZipCode = input.ZipCode?.Trim();
            await _userAddressRepository.SaveChangesAsync();

            if (!id.HasValue && user.DefaultShippingAddressId == null)
            {
                user.DefaultShippingAddressId = userAddress.Id;
                await _userManager.UpdateAsync(user);
            }

            return Result.Ok(userAddress);
        }

        public async Task<Result> SetDefaultShippingAddress(User user, long id)
        {
            if (!await _userAddressRepository.Query().AnyAsync(x => x.Id == id && x.UserId == user.Id))
            {
                return Result.Fail("address-not-found");
            }

            user.DefaultShippingAddressId = id;
            await _userManager.UpdateAsync(user);
            return Result.Ok();
        }

        public async Task<Result> DeleteAddress(User user, long id)
        {
            var userAddress = await _userAddressRepository.Query().FirstOrDefaultAsync(x => x.Id == id && x.UserId == user.Id);
            if (userAddress == null)
            {
                return Result.Fail("address-not-found");
            }

            if (user.DefaultShippingAddressId == id)
            {
                user.DefaultShippingAddressId = null;
            }

            if (user.DefaultBillingAddressId == id)
            {
                user.DefaultBillingAddressId = null;
            }

            await _userManager.UpdateAsync(user);
            _userAddressRepository.Remove(userAddress);
            await _userAddressRepository.SaveChangesAsync();
            return Result.Ok();
        }

        private async Task<string> CheckLocation(AddressInput input)
        {
            if (!await _countryRepository.Query().AnyAsync(x => x.Id == input.CountryId && x.IsShippingEnabled))
            {
                return "country-not-shippable";
            }

            if (!await _stateRepository.Query().AnyAsync(x => x.Id == input.StateOrProvinceId && x.CountryId == input.CountryId))
            {
                return "state-not-in-country";
            }

            if (input.DistrictId.HasValue && !await _districtRepository.Query().AnyAsync(x => x.Id == input.DistrictId.Value && x.StateOrProvinceId == input.StateOrProvinceId))
            {
                return "district-not-in-state";
            }

            return null;
        }

        /// <summary>A registered (non-guest) account by email, or null.</summary>
        private async Task<User> FindCustomer(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return null;
            }

            var user = await _userManager.FindByEmailAsync(email.Trim());
            return user == null || await _userManager.IsInRoleAsync(user, "guest") ? null : user;
        }
    }
}
