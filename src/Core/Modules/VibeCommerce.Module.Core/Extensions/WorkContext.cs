using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.Extensions;

public class WorkContext(UserManager<User> userManager,
                   IHttpContextAccessor contextAccessor,
                   IRepository<User> userRepository,
                   IConfiguration configuration) : IWorkContext
{
    private const string UserGuidCookiesName = "VibeUserGuid";

    /// <summary>
    /// Guest identity for headless clients (FrontStoreApi): sent by the client on every request and returned
    /// by the API when it creates a guest. The storefront keeps using the <c>VibeUserGuid</c> cookie.
    /// </summary>
    public const string GuestTokenHeader = "X-Guest-Token";
    private const long GuestRoleId = 3;

    private User _currentUser;
    private UserManager<User> _userManager = userManager;
    private HttpContext _httpContext = contextAccessor.HttpContext;
    private IRepository<User> _userRepository = userRepository;
    private readonly IConfiguration _configuration = configuration;

    public string GetCurrentHostName() => _httpContext.Request.Host.Value;

    public async Task<User> FindCurrentUser()
    {
        if (_currentUser != null)
        {
            return _currentUser;
        }

        _currentUser = await _userManager.GetUserAsync(_httpContext.User);
        if (_currentUser != null)
        {
            return _currentUser;
        }

        _currentUser = await FindGuestUser();
        return _currentUser;
    }

    public Task<User> FindGuestUser()
    {
        var guestGuid = GetGuestGuid();
        if (!guestGuid.HasValue)
        {
            return Task.FromResult<User>(null);
        }

        var guest = _userRepository.Query().Include(x => x.Roles).FirstOrDefault(x => x.UserGuid == guestGuid);
        // Only a guest account can be taken over with a guest token, never a registered one.
        var isGuest = guest != null && guest.Roles.Count == 1 && guest.Roles.First().RoleId == GuestRoleId;
        return Task.FromResult(isGuest ? guest : null);
    }

    public async Task<User> GetCurrentUser()
    {
        if (await FindCurrentUser() != null)
        {
            return _currentUser;
        }

        var userGuid = Guid.NewGuid();
        var dummyEmail = $"{userGuid}@guest.vibecommerce.com";
        _currentUser = new User
        {
            FullName = "Guest",
            UserGuid = userGuid,
            Email = dummyEmail,
            UserName = dummyEmail,
            Culture = _configuration.GetValue<string>("Global.DefaultCultureUI") ?? GlobalConfiguration.DefaultCulture
        };
        var abc = await _userManager.CreateAsync(_currentUser, "1qazZAQ!");
        await _userManager.AddToRoleAsync(_currentUser, "guest");
        if (GlobalConfiguration.HostKind == Infrastructure.Modules.ModuleKind.FrontStoreApi)
        {
            _httpContext.Response.Headers[GuestTokenHeader] = _currentUser.UserGuid.ToString();
        }
        else
        {
            SetUserGuidCookies();
        }

        return _currentUser;
    }

    /// <summary>The guest token header (headless clients) or the storefront cookie; malformed values are ignored.</summary>
    private Guid? GetGuestGuid()
    {
        if (Guid.TryParse(_httpContext.Request.Headers[GuestTokenHeader].ToString(), out var fromHeader))
        {
            return fromHeader;
        }

        return Guid.TryParse(_httpContext.Request.Cookies[UserGuidCookiesName], out var fromCookie) ? fromCookie : null;
    }

    private void SetUserGuidCookies()
    {
        _httpContext.Response.Cookies.Append(UserGuidCookiesName, _currentUser.UserGuid.ToString(), new CookieOptions
        {
            Expires = DateTime.UtcNow.AddYears(5),
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Strict
        });
    }
}
