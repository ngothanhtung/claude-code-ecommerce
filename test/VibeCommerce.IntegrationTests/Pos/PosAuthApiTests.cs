using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Core.FrontStorePosApi.Controllers;
using VibeCommerce.Module.Core.FrontStorePosApi.Security;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Pos.Security;
using VibeCommerce.Module.Pos.Services;
using Xunit;
using static VibeCommerce.IntegrationTests.Pos.PosTestHelpers;

namespace VibeCommerce.IntegrationTests.Pos;

/// <summary>"Thu ngân đăng nhập vào máy bán hàng" and the host's closed-by-default policy.</summary>
[Collection(PosCollection.Name)]
public class PosAuthApiTests(PosApiFactory factory)
{
    [Fact]
    public async Task A_cashier_with_pos_sell_gets_tokens_and_sees_the_register()
    {
        var device = await Pair(factory);
        var cashier = await Staff(factory, PosPermissions.Sell);

        var tokens = await SignIn(factory, device, cashier);
        var me = await Client(factory, device, tokens.AccessToken).GetAsync("pos/v1/auth/me");

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var body = await Json(me);
        Assert.Equal(cashier.Id, body.GetProperty("id").GetInt64());
        Assert.Equal(device.RegisterId, body.GetProperty("register").GetProperty("id").GetInt64());
        Assert.Equal(device.DeviceId, body.GetProperty("device").GetProperty("id").GetInt64());
        Assert.Contains("pos.sell", body.GetProperty("permissions").EnumerateArray().Select(x => x.GetString()));
        Assert.False(string.IsNullOrEmpty(body.GetProperty("store").GetProperty("currencyCulture").GetString()));
        Assert.True(body.GetProperty("store").GetProperty("currencyDecimalPlace").GetInt32() >= 0);
    }

    [Fact]
    public async Task Staff_without_pos_sell_is_refused_with_its_own_code()
    {
        var device = await Pair(factory);
        var staff = await Staff(factory, "orders.view");

        var response = await PostLogin(Client(factory, device), staff.Email!);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(PosErrors.PermissionRequired, await Code(response));
    }

    [Theory]
    [InlineData(AccountType.Customer)]
    [InlineData(AccountType.Vendor)]
    [InlineData(AccountType.Shipper)]
    public async Task Other_account_types_get_the_wrong_password_answer(AccountType type)
    {
        var device = await Pair(factory);
        var account = await Account(factory, type);
        var cashier = await Staff(factory, PosPermissions.Sell);

        var other = await PostLogin(Client(factory, device), account.Email!);
        var wrongPassword = await PostLogin(Client(factory, device), cashier.Email!, "not-the-password-1");

        Assert.Equal(HttpStatusCode.Unauthorized, other.StatusCode);
        Assert.Equal(wrongPassword.StatusCode, other.StatusCode);
        Assert.Equal(PosAuthApiController.InvalidCredentials, await Code(other));
        Assert.Equal(await Code(wrongPassword), await Code(other));
    }

    [Fact]
    public async Task Five_wrong_passwords_lock_the_account()
    {
        var device = await Pair(factory);
        var cashier = await Staff(factory, PosPermissions.Sell);
        for (var i = 0; i < 5; i++)
        {
            await PostLogin(Client(factory, device), cashier.Email!, "wrong-password-1");
        }

        var response = await PostLogin(Client(factory, device), cashier.Email!);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(PosAuthApiController.LockedOut, await Code(response));
    }

    [Fact]
    public async Task An_account_with_two_factor_needs_its_code_before_getting_tokens()
    {
        var device = await Pair(factory);
        var cashier = await Staff(factory, PosPermissions.Sell);
        var (key, recoveryCodes) = await factory.InScope(async services =>
        {
            var users = services.GetRequiredService<UserManager<User>>();
            var user = await users.FindByIdAsync(cashier.Id.ToString());
            await users.ResetAuthenticatorKeyAsync(user!);
            await users.SetTwoFactorEnabledAsync(user!, true);
            return (await users.GetAuthenticatorKeyAsync(user!), (await users.GenerateNewTwoFactorRecoveryCodesAsync(user!, 2))!.ToArray());
        });
        var client = Client(factory, device);

        var login = await PostLogin(client, cashier.Email!);
        Assert.Equal(HttpStatusCode.Accepted, login.StatusCode);
        var challenge = await Json(login);
        Assert.True(challenge.GetProperty("requiresTwoFactor").GetBoolean());
        Assert.False(challenge.TryGetProperty("accessToken", out _));
        var token = challenge.GetProperty("twoFactorToken").GetString();

        var wrong = await client.PostAsJsonAsync("pos/v1/auth/login-2fa", new { twoFactorToken = token, code = "000000" });
        Assert.Equal(PosAuthApiController.TwoFactorInvalid, await Code(wrong));

        // On another device the token is worthless.
        var elsewhere = await Client(factory, await Pair(factory)).PostAsJsonAsync("pos/v1/auth/login-2fa", new { twoFactorToken = token, code = Totp(key!) });
        Assert.Equal(PosAuthApiController.TwoFactorExpired, await Code(elsewhere));

        var ok = await client.PostAsJsonAsync("pos/v1/auth/login-2fa", new { twoFactorToken = token, code = Totp(key!) });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.False(string.IsNullOrEmpty((await ReadTokens(ok)).AccessToken));

        var recovery = await client.PostAsJsonAsync("pos/v1/auth/login-2fa", new { twoFactorToken = token, code = recoveryCodes[0], useRecoveryCode = true });
        Assert.Equal(HttpStatusCode.OK, recovery.StatusCode);
    }

    [Fact]
    public async Task A_token_only_works_on_the_device_it_was_issued_on()
    {
        var (_, _, client) = await Cashier(factory);
        var token = client.DefaultRequestHeaders.Authorization!.Parameter;
        var otherDevice = await Pair(factory);

        var response = await Client(factory, otherDevice, token).GetAsync("pos/v1/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(PosSessionDeviceMiddleware.TokenDeviceMismatch, await Code(response));
    }

    [Fact]
    public async Task Refresh_works_on_the_same_device_only()
    {
        var device = await Pair(factory);
        var cashier = await Staff(factory, PosPermissions.Sell);
        var tokens = await SignIn(factory, device, cashier);

        var refreshed = await Client(factory, device).PostAsJsonAsync("pos/v1/auth/refresh", new { refreshToken = tokens.RefreshToken });
        var elsewhere = await Client(factory, await Pair(factory)).PostAsJsonAsync("pos/v1/auth/refresh", new { refreshToken = tokens.RefreshToken });

        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var fresh = await ReadTokens(refreshed);
        Assert.Equal(HttpStatusCode.OK, (await Client(factory, device, fresh.AccessToken).GetAsync("pos/v1/auth/me")).StatusCode);
        Assert.Equal(PosAuthApiController.InvalidRefreshToken, await Code(elsewhere));
    }

    [Fact]
    public async Task Taking_pos_sell_away_stops_the_next_command_and_the_refresh()
    {
        var device = await Pair(factory);
        var cashier = await Staff(factory, PosPermissions.Sell);
        var tokens = await SignIn(factory, device, cashier);

        await RemovePermissions(factory, cashier.Id);

        Assert.Equal(HttpStatusCode.Forbidden, (await Client(factory, device, tokens.AccessToken).GetAsync("pos/v1/auth/me")).StatusCode);
        var refresh = await Client(factory, device).PostAsJsonAsync("pos/v1/auth/refresh", new { refreshToken = tokens.RefreshToken });
        Assert.Equal(HttpStatusCode.Forbidden, refresh.StatusCode);
        Assert.Equal(PosErrors.PermissionRequired, await Code(refresh));
    }

    [Fact]
    public async Task A_disabled_account_cannot_refresh()
    {
        var device = await Pair(factory);
        var cashier = await Staff(factory, PosPermissions.Sell);
        var tokens = await SignIn(factory, device, cashier);
        await factory.InScope(async services =>
        {
            var users = services.GetRequiredService<UserManager<User>>();
            var user = await users.FindByIdAsync(cashier.Id.ToString());
            user!.IsActive = false;
            await users.UpdateAsync(user);
            await users.UpdateSecurityStampAsync(user);
        });

        var refresh = await Client(factory, device).PostAsJsonAsync("pos/v1/auth/refresh", new { refreshToken = tokens.RefreshToken });

        Assert.Equal(PosAuthApiController.InvalidRefreshToken, await Code(refresh));
    }

    [Fact]
    public async Task Every_endpoint_is_closed_by_default_to_signed_in_cashiers()
    {
        var options = factory.Services.GetRequiredService<IOptions<AuthorizationOptions>>().Value;
        Assert.Same(PosAuthorization.Cashier, options.FallbackPolicy);
        Assert.Same(PosAuthorization.Cashier, options.DefaultPolicy);

        var device = await Pair(factory);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client(factory, device).GetAsync("pos/v1/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client(factory, device, "not-a-token").GetAsync("pos/v1/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Sign_ins_and_failures_are_in_the_audit_log()
    {
        var device = await Pair(factory);
        var cashier = await Staff(factory, PosPermissions.Sell);
        await PostLogin(Client(factory, device), cashier.Email!, "wrong-password-1");
        var tokens = await SignIn(factory, device, cashier);
        await Client(factory, device, tokens.AccessToken).PostAsync("pos/v1/auth/logout", null);

        var actions = await factory.InScope(services => services.GetRequiredService<VibeDbContext>().Set<AuditLog>()
            .Where(x => x.UserId == cashier.Id).OrderBy(x => x.Id).Select(x => x.Action).ToListAsync());

        Assert.Equal(["auth.pos.login-failed", "auth.pos.login", "auth.pos.logout"], actions);
    }
}
