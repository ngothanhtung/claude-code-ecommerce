namespace VibeCommerce.Module.Core.Models;

/// <summary>
/// The "Khách lẻ" account the cash registers sell to when the buyer gives no details: a Customer account with the
/// guest role, disabled (it never signs in) and without an email, seeded by the migrator (Module.Pos). It is a technical
/// account, so the admin customer list and pickers leave it out (matched by its fixed user name).
/// </summary>
public static class WalkInCustomer
{
    public const string UserName = "walk-in@pos.invalid";

    public const string NormalizedUserName = "WALK-IN@POS.INVALID";

    public const string FullName = "Khách lẻ";
}
