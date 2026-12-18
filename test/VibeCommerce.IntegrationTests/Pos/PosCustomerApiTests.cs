using System;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Pos.Data;
using VibeCommerce.Module.Pos.Services;
using Xunit;
using static VibeCommerce.IntegrationTests.Pos.PosTestHelpers;

namespace VibeCommerce.IntegrationTests.Pos;

/// <summary>Customer scenarios of spec <c>pos-sales</c> ("Khách lẻ và khách có tài khoản") over PostgreSQL.</summary>
[Collection(PosCollection.Name)]
public class PosCustomerApiTests(PosApiFactory factory)
{
    /// <summary>A unique Vietnamese mobile number such as "09xxxxxxxx".</summary>
    private static string NewPhone() => "09" + Random.Shared.Next(10_000_000, 99_999_999);

    private Task<User> Account(string fullName, string phone, AccountType type = AccountType.Customer, long roleId = PosCustomerService.CustomerRoleId) =>
        factory.InScope(async services =>
        {
            var db = services.GetRequiredService<VibeDbContext>();
            var email = TestData.Unique("k") + "@test.local";
            var user = new User
            {
                UserName = email,
                NormalizedUserName = email.ToUpperInvariant(),
                Email = email,
                NormalizedEmail = email.ToUpperInvariant(),
                FullName = fullName,
                PhoneNumber = phone,
                AccountType = type,
                SecurityStamp = Guid.NewGuid().ToString(),
                CreatedOn = DateTimeOffset.UtcNow,
                LatestUpdatedOn = DateTimeOffset.UtcNow
            };
            user.Roles.Add(new UserRole { RoleId = roleId, User = user });
            db.Add(user);
            await db.SaveChangesAsync();
            return user;
        });

    [Fact]
    public async Task Searching_a_phone_finds_customers_only_whatever_the_format()
    {
        var (_, _, client) = await Cashier(factory);
        var phone = NewPhone();
        var spaced = $"+84 {phone[1..3]} {phone[3..6]} {phone[6..]}";
        var customer = await Account("Nguyễn Văn A", spaced);
        var fromBook = await Account("Trần Thị Sổ", null);
        await factory.InScope(async services =>
        {
            var db = services.GetRequiredService<VibeDbContext>();
            var address = new Address { AddressLine1 = "1 Lê Lợi", ContactName = "Trần Thị Sổ", Phone = phone, CountryId = "VN", StateOrProvinceId = 79 };
            db.Add(new UserAddress { UserId = fromBook.Id, Address = address, AddressType = AddressType.Shipping });
            await db.SaveChangesAsync();
            return 0;
        });
        await Account("Khách vãng lai", phone, roleId: PosSeed.GuestRoleId);
        await Account("Nhân viên", phone, AccountType.Staff, roleId: 1);
        await Account("Người bán", phone, AccountType.Vendor, roleId: 4);
        await Account("Người giao hàng", phone, AccountType.Shipper, roleId: 5);

        var found = await client.GetFromJsonAsync<PosCustomer[]>($"pos/v1/customers?q={phone}");

        Assert.Equal(new[] { customer.Id, fromBook.Id }.Order(), found!.Select(x => x.Id).Order());
    }

    [Fact]
    public async Task Searching_by_name_ignores_accents_and_by_email_ignores_case()
    {
        var (_, _, client) = await Cashier(factory);
        var unique = TestData.Unique("Hoàng");
        var customer = await Account($"Lê {unique} Minh", NewPhone());

        var byName = await client.GetFromJsonAsync<PosCustomer[]>($"pos/v1/customers?q={Uri.EscapeDataString("le " + unique.Replace("à", "a").ToLowerInvariant())}");
        Assert.Contains(customer.Id, byName!.Select(x => x.Id));

        var byEmail = await client.GetFromJsonAsync<PosCustomer[]>($"pos/v1/customers?q={Uri.EscapeDataString(customer.Email!.ToUpperInvariant())}");
        Assert.Equal([customer.Id], byEmail!.Select(x => x.Id));
    }

    [Fact]
    public async Task Creating_a_customer_without_email_makes_a_registered_account_that_gets_no_email()
    {
        var (_, _, client) = await Cashier(factory);
        var phone = NewPhone();

        var response = await client.PostAsJsonAsync("pos/v1/customers", new { fullName = "Nguyễn Văn B", phone });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<PosCustomer>();
        Assert.Null(created!.Email);
        var user = await factory.InScope(services => services.GetRequiredService<VibeDbContext>().Users.AsNoTracking()
            .Include(x => x.Roles).SingleAsync(x => x.Id == created.Id));
        Assert.Equal(AccountType.Customer, user.AccountType);
        Assert.Null(user.Email);
        Assert.EndsWith(PosCustomerService.NoEmailDomain, user.UserName);
        Assert.Null(user.PasswordHash);
        Assert.Equal([PosCustomerService.CustomerRoleId], user.Roles.Select(x => x.RoleId));

        // Found again by phone.
        var found = await client.GetFromJsonAsync<PosCustomer[]>($"pos/v1/customers?q={phone}");
        Assert.Equal([created.Id], found!.Select(x => x.Id));
    }

    [Fact]
    public async Task Creating_a_customer_checks_name_phone_and_email()
    {
        var (_, _, client) = await Cashier(factory);
        var existing = await Account("Đã có", NewPhone());

        async Task<string> Fail(object body)
        {
            var response = await client.PostAsJsonAsync("pos/v1/customers", body);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
            return await Code(response);
        }

        Assert.Equal(PosErrors.CustomerNameRequired, await Fail(new { fullName = " ", phone = NewPhone() }));
        Assert.Equal(PosErrors.CustomerPhoneInvalid, await Fail(new { fullName = "C", phone = "abc" }));
        Assert.Equal(PosErrors.CustomerEmailInvalid, await Fail(new { fullName = "C", phone = NewPhone(), email = "khong-phai-email" }));
        Assert.Equal(PosErrors.CustomerEmailTaken, await Fail(new { fullName = "C", phone = NewPhone(), email = existing.Email!.ToUpperInvariant() }));

        var withEmail = await client.PostAsJsonAsync("pos/v1/customers", new { fullName = "Có email", phone = NewPhone(), email = TestData.Unique("moi") + "@test.local" });
        Assert.Equal(HttpStatusCode.Created, withEmail.StatusCode);
    }

    [Theory]
    [InlineData("0901234567", "0901234567")]
    [InlineData("+84 90 123 4567", "0901234567")]
    [InlineData("090.123.4567", "0901234567")]
    [InlineData("901234567", "0901234567")]
    [InlineData("12345", null)]
    [InlineData("Nguyễn", null)]
    [InlineData("a@b.vn", null)]
    public void Phone_digits(string text, string expected) => Assert.Equal(expected, PosCustomerService.PhoneDigits(text));
}
