using VibeCommerce.Infrastructure.Modules;

namespace VibeCommerce.Module.Core.Models;

/// <summary>
/// Which side of the business an account belongs to. Customers, back-office staff and vendors share the users / roles
/// tables but never each other's sign-in: every host accepts one account type only (<see cref="AccountTypes.SignsInTo"/>),
/// and a role belongs to one account type (<see cref="Role.Scope"/>).
/// </summary>
public enum AccountType
{
    /// <summary>Shoppers, including the guest accounts created for anonymous carts.</summary>
    Customer = 1,

    /// <summary>Back-office staff (admins and staff roles).</summary>
    Staff = 2,

    /// <summary>Vendor users (the vendor portal; no host accepts them yet).</summary>
    Vendor = 3
}

public static class AccountTypes
{
    /// <summary>The account type a host signs in: staff for the back office, customers for both storefronts.</summary>
    public static AccountType? SignsInTo(ModuleKind host) => host switch
    {
        ModuleKind.BackOfficeApi => AccountType.Staff,
        ModuleKind.FrontStoreWeb or ModuleKind.FrontStoreApi => AccountType.Customer,
        _ => null
    };

    /// <summary>The account may sign in to <paramref name="host"/> (active, not deleted, of the host's account type).</summary>
    public static bool CanSignIn(User user, ModuleKind host) =>
        user is { IsDeleted: false, IsActive: true } && user.AccountType == SignsInTo(host);
}
