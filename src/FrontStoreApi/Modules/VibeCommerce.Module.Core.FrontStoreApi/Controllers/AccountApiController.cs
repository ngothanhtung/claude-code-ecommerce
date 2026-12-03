using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.FrontStoreApi.Controllers
{
    /// <summary>The signed-in shopper's profile and password.</summary>
    [Authorize]
    [Route(Prefix + "/me")]
    public class AccountApiController : StoreApiControllerBase
    {
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;

        public AccountApiController(UserManager<User> userManager, SignInManager<User> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        public class ProfileDto
        {
            public long Id { get; set; }

            public string Email { get; set; }

            public string FullName { get; set; }

            public string PhoneNumber { get; set; }

            /// <summary>Saved language (e.g. "vi-VN"), or null for the store default.</summary>
            public string Culture { get; set; }

            public long? DefaultShippingAddressId { get; set; }
        }

        public class UpdateProfileRequest
        {
            [Required, StringLength(450)]
            public string FullName { get; set; }

            [Phone, StringLength(450)]
            public string PhoneNumber { get; set; }
        }

        public class ChangePasswordRequest
        {
            [Required]
            public string CurrentPassword { get; set; }

            [Required, StringLength(100)]
            public string NewPassword { get; set; }
        }

        [HttpGet]
        [ProducesResponseType(typeof(ProfileDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> Get()
        {
            var user = await _userManager.GetUserAsync(User);
            return user == null ? Unauthorized() : Ok(ToDto(user));
        }

        /// <summary>Updates name and phone number.</summary>
        [HttpPut]
        [ProducesResponseType(typeof(ProfileDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> Update(UpdateProfileRequest request)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Unauthorized();
            }

            user.FullName = request.FullName.Trim();
            user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return ValidationProblem(ModelState);
            }

            return Ok(ToDto(user));
        }

        /// <summary>
        /// Changes the password. The security stamp changes, so existing refresh tokens stop working; the response
        /// body is a fresh token pair. 422 <c>invalid-password</c>; 400 with <c>errors.newPassword</c> for the policy.
        /// </summary>
        [HttpPost("password")]
        [EnableRateLimiting(RateLimits.Auth)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Unauthorized();
            }

            var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
            if (!result.Succeeded)
            {
                if (result.Errors.Any(e => e.Code == "PasswordMismatch"))
                {
                    return Failure("invalid-password", "The current password is not correct.");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("newPassword", error.Description);
                }

                return ValidationProblem(ModelState);
            }

            var principal = await _signInManager.CreateUserPrincipalAsync(user);
            return SignIn(principal, IdentityConstants.BearerScheme);
        }

        private static ProfileDto ToDto(User user) => new ProfileDto
        {
            Id = user.Id,
            Email = user.Email,
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber,
            Culture = user.Culture,
            DefaultShippingAddressId = user.DefaultShippingAddressId
        };
    }
}
