using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Core.Models;
using Xunit;

namespace VibeCommerce.Module.Core.Tests.Models;

public class AccountTypesTests
{
    [Theory]
    [InlineData(AccountType.Staff, ModuleKind.BackOfficeApi, true)]
    [InlineData(AccountType.Customer, ModuleKind.BackOfficeApi, false)]
    [InlineData(AccountType.Vendor, ModuleKind.BackOfficeApi, false)]
    [InlineData(AccountType.Customer, ModuleKind.FrontStoreWeb, true)]
    [InlineData(AccountType.Customer, ModuleKind.FrontStoreApi, true)]
    [InlineData(AccountType.Staff, ModuleKind.FrontStoreWeb, false)]
    [InlineData(AccountType.Staff, ModuleKind.FrontStoreApi, false)]
    [InlineData(AccountType.Vendor, ModuleKind.FrontStoreApi, false)]
    public void Each_Host_Signs_In_One_Account_Type(AccountType type, ModuleKind host, bool expected)
    {
        Assert.Equal(expected, AccountTypes.CanSignIn(new User { AccountType = type }, host));
    }

    [Fact]
    public void Disabled_Or_Deleted_Accounts_Cannot_Sign_In()
    {
        Assert.False(AccountTypes.CanSignIn(new User { AccountType = AccountType.Staff, IsActive = false }, ModuleKind.BackOfficeApi));
        Assert.False(AccountTypes.CanSignIn(new User { AccountType = AccountType.Customer, IsDeleted = true }, ModuleKind.FrontStoreWeb));
        Assert.False(AccountTypes.CanSignIn(null, ModuleKind.FrontStoreWeb));
    }

    [Fact]
    public void New_Accounts_Are_Active_Customers()
    {
        var user = new User();
        Assert.Equal(AccountType.Customer, user.AccountType);
        Assert.True(user.IsActive);
    }
}
