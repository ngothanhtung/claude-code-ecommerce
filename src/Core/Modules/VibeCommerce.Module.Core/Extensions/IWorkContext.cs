using System.Threading.Tasks;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.Extensions;

public interface IWorkContext
{
    string GetCurrentHostName();

    /// <summary>The signed-in user, else the current guest (created on first use, see the guest cookie / X-Guest-Token).</summary>
    Task<User> GetCurrentUser();

    /// <summary>The signed-in user or an existing guest; null when there is neither. Never creates a guest account.</summary>
    Task<User> FindCurrentUser();

    /// <summary>
    /// The guest of this browser / client (guest cookie or X-Guest-Token), ignoring who is signed in; null when there
    /// is none. Sign-in handlers use it: after signing in, the current user is already the account.
    /// </summary>
    Task<User> FindGuestUser();
}
