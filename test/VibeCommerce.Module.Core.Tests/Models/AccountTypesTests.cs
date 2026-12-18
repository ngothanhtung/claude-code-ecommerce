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
    [InlineData(AccountType.Vendor, ModuleKind.FrontStoreWeb, true)]
    [InlineData(AccountType.Vendor, ModuleKind.FrontStoreApi, true)]
    [InlineData(AccountType.Shipper, ModuleKind.FrontStoreWeb, true)]
    [InlineData(AccountType.Shipper, ModuleKind.FrontStoreApi, true)]
    [InlineData(AccountType.Shipper, ModuleKind.BackOfficeApi, false)]
    [InlineData(AccountType.Staff, ModuleKind.FrontStorePosApi, true)]
    [InlineData(AccountType.Customer, ModuleKind.FrontStorePosApi, false)]
    [InlineData(AccountType.Vendor, ModuleKind.FrontStorePosApi, false)]
    [InlineData(AccountType.Shipper, ModuleKind.FrontStorePosApi, false)]
    public void Each_Host_Accepts_Its_Account_Types(AccountType type, ModuleKind host, bool expected)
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
    public void Sign_In_Pages_Sign_In_Staff_In_The_Back_Office_And_Customers_In_The_Storefronts_Unless_They_Say_Otherwise()
    {
        Assert.Equal(AccountType.Staff, AccountTypes.DefaultFor(ModuleKind.BackOfficeApi));
        Assert.Equal(AccountType.Customer, AccountTypes.DefaultFor(ModuleKind.FrontStoreWeb));
        Assert.Equal(AccountType.Customer, AccountTypes.DefaultFor(ModuleKind.FrontStoreApi));
        Assert.Equal(AccountType.Staff, AccountTypes.DefaultFor(ModuleKind.FrontStorePosApi));
        Assert.Equal("shipper", AccountTypes.Audience(AccountType.Shipper));
        Assert.Equal("vendor", AccountTypes.Audience(AccountType.Vendor));
    }

    [Fact]
    public void New_Accounts_Are_Active_Customers()
    {
        var user = new User();
        Assert.Equal(AccountType.Customer, user.AccountType);
        Assert.True(user.IsActive);
    }
}
