using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.Extensions;

/// <summary>
/// Staff, vendor and shipper passwords: at least 8 characters with a letter and a digit (customers keep the store's looser
/// rule, see the Identity options in Hosting).
/// </summary>
public class StaffPasswordValidator : IPasswordValidator<User>
{
    public const int MinLength = 8;

    public Task<IdentityResult> ValidateAsync(UserManager<User> manager, User user, string password)
    {
        if (user.AccountType == AccountType.Customer || password == null)
        {
            return Task.FromResult(IdentityResult.Success);
        }

        if (password.Length < MinLength || !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            return Task.FromResult(IdentityResult.Failed(new IdentityError
            {
                Code = "StaffPasswordTooWeak",
                Description = "Mật khẩu cần ít nhất 8 ký tự, gồm cả chữ và số."
            }));
        }

        return Task.FromResult(IdentityResult.Success);
    }
}
