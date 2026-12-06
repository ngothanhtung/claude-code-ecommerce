using System.Threading.Tasks;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.Models;
using Xunit;

namespace VibeCommerce.Module.Core.Tests.Extensions;

public class StaffPasswordValidatorTests
{
    private static Task<bool> Valid(AccountType type, string password) =>
        new StaffPasswordValidator().ValidateAsync(null, new User { AccountType = type }, password).ContinueWith(x => x.Result.Succeeded);

    [Theory]
    [InlineData("abc12345")]
    [InlineData("Mậtkhẩu2026")]
    public async Task Staff_password_with_letters_and_digits_and_eight_characters_passes(string password) =>
        Assert.True(await Valid(AccountType.Staff, password));

    [Theory]
    [InlineData("abc1234")]
    [InlineData("abcdefgh")]
    [InlineData("12345678")]
    public async Task Weak_staff_and_vendor_passwords_fail(string password)
    {
        Assert.False(await Valid(AccountType.Staff, password));
        Assert.False(await Valid(AccountType.Vendor, password));
    }

    [Fact]
    public async Task Customers_keep_the_store_rule() => Assert.True(await Valid(AccountType.Customer, "1234"));
}
