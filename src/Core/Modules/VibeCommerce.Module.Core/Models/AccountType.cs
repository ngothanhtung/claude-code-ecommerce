using System.Collections.Generic;
using System.Linq;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Infrastructure.Security;

namespace VibeCommerce.Module.Core.Models;

/// <summary>
/// Which side of the business an account belongs to. Customers, back-office staff, vendors and shippers share the users /
/// roles tables but never each other's sign-in: every host accepts some account types only (<see cref="AccountTypes.AcceptedBy"/>),
/// each sign-in page / endpoint signs in one type, and a role belongs to one account type (<see cref="Role.Scope"/>).
/// </summary>
public enum AccountType
{
    /// <summary>Shoppers, including the guest accounts created for anonymous carts.</summary>
    Customer = 1,

    /// <summary>Back-office staff (admins and staff roles).</summary>
    Staff = 2,

    /// <summary>Users of a vendor (seller): the vendor portal on the storefront hosts (/vendor, store/v1/vendor).</summary>
    Vendor = 3,

    /// <summary>The shop's own delivery people: the shipper portal on the storefront hosts (/shipper, store/v1/shipper).</summary>
    Shipper = 4
}

public static class AccountTypes
{
    private static readonly AccountType[] Storefront = [AccountType.Customer, AccountType.Vendor, AccountType.Shipper];

    /// <summary>
    /// The account types a host lets in: staff in the back office and at the cash registers (POS); customers, vendors
    /// and shippers in the storefronts.
    /// </summary>
    public static IReadOnlyList<AccountType> AcceptedBy(ModuleKind host) => host switch
    {
        ModuleKind.BackOfficeApi or ModuleKind.FrontStorePosApi => [AccountType.Staff],
        ModuleKind.FrontStoreWeb or ModuleKind.FrontStoreApi => Storefront,
        _ => []
    };

    /// <summary>
    /// The type a sign-in signs in when the endpoint does not say otherwise (<c>SignInAudience</c>): staff in the back office
    /// and at the cash registers, customers in the storefronts (shop login, registration, Google / Facebook).
    /// </summary>
    public static AccountType? DefaultFor(ModuleKind host) => host switch
    {
        ModuleKind.BackOfficeApi or ModuleKind.FrontStorePosApi => AccountType.Staff,
        ModuleKind.FrontStoreWeb or ModuleKind.FrontStoreApi => AccountType.Customer,
        _ => null
    };

    /// <summary>The account may hold a session on <paramref name="host"/> (active, not deleted, of a type the host accepts).</summary>
    public static bool CanSignIn(User user, ModuleKind host) =>
        user is { IsDeleted: false, IsActive: true } && AcceptedBy(host).Contains(user.AccountType);

    /// <summary>Value of the <see cref="AccountAudiences.ClaimType"/> claim.</summary>
    public static string Audience(AccountType type) => type switch
    {
        AccountType.Staff => AccountAudiences.Staff,
        AccountType.Vendor => AccountAudiences.Vendor,
        AccountType.Shipper => AccountAudiences.Shipper,
        _ => AccountAudiences.Customer
    };
}
