using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.Extensions;

/// <summary>
/// The account type the current request's sign-in is for (per request). Unset = the host's default
/// (<see cref="AccountTypes.DefaultFor"/>: customers in the storefronts), so the shop login, registration and Google / Facebook
/// never sign in a vendor or shipper; the portal sign-in endpoints set it to their own type before signing in.
/// </summary>
public sealed class SignInAudience
{
    public AccountType? Expected { get; set; }
}
