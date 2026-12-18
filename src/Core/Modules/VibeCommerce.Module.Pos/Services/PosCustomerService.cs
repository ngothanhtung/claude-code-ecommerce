using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Pos.Data;

namespace VibeCommerce.Module.Pos.Services;

/// <summary>A customer as the cashier picks one (Email null for accounts created at the counter without one).</summary>
public record PosCustomer(long Id, string FullName, string Email, string Phone);

public record PosCustomerInput(string FullName, string Phone, string Email);

/// <summary>
/// Customers at the counter (spec <c>pos-sales</c>, "Khách lẻ và khách có tài khoản"): search by phone (account or address
/// book), email or name among registered customer accounts, and quick creation with name + phone (email optional).
/// </summary>
public interface IPosCustomerService
{
    /// <summary>At most <see cref="PosCustomerService.MaxResults"/>; phone-like text searches phones, text with "@" emails, else names.</summary>
    Task<IList<PosCustomer>> Search(string text);

    Task<Result<PosCustomer>> Create(PosCustomerInput input);
}

public class PosCustomerService(
    IRepository<User> userRepository,
    IRepository<UserAddress> userAddressRepository,
    UserManager<User> userManager,
    IDomainEventPublisher events) : IPosCustomerService
{
    public const int MaxResults = 20;

    /// <summary>Seeded role "customer" (CoreSeedData).</summary>
    public const long CustomerRoleId = 2;

    /// <summary>User name of a customer created without an email: never deliverable, never a sign-in name anyone types.</summary>
    public const string NoEmailDomain = "@pos.invalid";

    private readonly IRepository<User> _userRepository = userRepository;
    private readonly IRepository<UserAddress> _userAddressRepository = userAddressRepository;
    private readonly UserManager<User> _userManager = userManager;
    private readonly IDomainEventPublisher _events = events;

    /// <summary>Registered customers: customer accounts that are not guests (the walk-in account is a guest too).</summary>
    private IQueryable<User> Customers() => _userRepository.Query()
        .Where(x => x.AccountType == AccountType.Customer && x.IsActive && !x.IsDeleted
            && !x.Roles.Any(r => r.RoleId == PosSeed.GuestRoleId)
            && x.NormalizedUserName != WalkInCustomer.NormalizedUserName);

    public async Task<IList<PosCustomer>> Search(string text)
    {
        text = text?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return [];
        }

        var query = Customers();
        var phone = PhoneDigits(text);
        if (phone != null)
        {
            // "0901234567" also matches "+84 90 123 4567" (stored with spaces, dots or dashes).
            var international = "84" + phone[1..];
            var fromBook = _userAddressRepository.Query()
                .Where(ua => ua.Address.Phone != null
                    && (ua.Address.Phone.Replace(" ", "").Replace(".", "").Replace("-", "").Contains(phone)
                        || ua.Address.Phone.Replace(" ", "").Replace(".", "").Replace("-", "").Contains(international)))
                .Select(ua => ua.UserId);
            query = query.Where(x =>
                (x.PhoneNumber != null
                    && (x.PhoneNumber.Replace(" ", "").Replace(".", "").Replace("-", "").Contains(phone)
                        || x.PhoneNumber.Replace(" ", "").Replace(".", "").Replace("-", "").Contains(international)))
                || fromBook.Contains(x.Id));
        }
        else if (text.Contains('@'))
        {
            var email = text.ToUpperInvariant();
            query = query.Where(x => x.NormalizedEmail != null && x.NormalizedEmail.Contains(email));
        }
        else
        {
            query = query.WhereContainsText(x => x.FullName, text);
        }

        var rows = await query
            .OrderBy(x => x.FullName).ThenBy(x => x.Id)
            .Take(MaxResults)
            .Select(x => new { x.Id, x.FullName, x.Email, x.PhoneNumber })
            .ToListAsync();
        return [.. rows.Select(x => new PosCustomer(x.Id, x.FullName, x.Email, x.PhoneNumber))];
    }

    public async Task<Result<PosCustomer>> Create(PosCustomerInput input)
    {
        var name = input.FullName?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            return Result.Fail<PosCustomer>(PosErrors.CustomerNameRequired);
        }

        var phone = input.Phone?.Trim();
        if (PhoneDigits(phone ?? "") == null)
        {
            return Result.Fail<PosCustomer>(PosErrors.CustomerPhoneInvalid);
        }

        var email = string.IsNullOrWhiteSpace(input.Email) ? null : input.Email.Trim();
        if (email != null && (!new EmailAddressAttribute().IsValid(email) || email.EndsWith(NoEmailDomain, StringComparison.OrdinalIgnoreCase)))
        {
            return Result.Fail<PosCustomer>(PosErrors.CustomerEmailInvalid);
        }

        if (email != null)
        {
            // Emails are unique across customers, staff and portal accounts (they are the user names).
            var normalized = email.ToUpperInvariant();
            if (await _userRepository.Query().AnyAsync(x => x.NormalizedEmail == normalized || x.NormalizedUserName == normalized))
            {
                return Result.Fail<PosCustomer>(PosErrors.CustomerEmailTaken);
            }
        }

        var user = new User
        {
            AccountType = AccountType.Customer,
            UserName = email ?? $"pos-{Guid.NewGuid():N}{NoEmailDomain}",
            Email = email,
            FullName = name,
            PhoneNumber = phone
        };
        user.Roles.Add(new UserRole { RoleId = CustomerRoleId, User = user });

        // No password: the customer signs in later through "forgot password" (when an email was given).
        var result = await _userManager.CreateAsync(user);
        if (!result.Succeeded)
        {
            return Result.Fail<PosCustomer>(result.Errors.Any(e => e.Code is "DuplicateUserName" or "DuplicateEmail")
                ? PosErrors.CustomerEmailTaken
                : PosErrors.CustomerEmailInvalid);
        }

        await _events.Publish(new CustomerRegistered { UserId = user.Id });
        return Result.Ok(new PosCustomer(user.Id, user.FullName, user.Email, user.PhoneNumber));
    }

    /// <summary>
    /// Local digits of a phone number ("0901234567") when the text is one: digits with optional spaces, dots, dashes,
    /// parentheses and a leading "+"; "+84…"/"84…" become "0…". At least 6 digits. Null = not a phone number.
    /// </summary>
    public static string PhoneDigits(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Any(c => !(char.IsAsciiDigit(c) || c is ' ' or '.' or '-' or '(' or ')' or '+')))
        {
            return null;
        }

        var digits = new string([.. text.Where(char.IsAsciiDigit)]);
        if (digits.Length < 6)
        {
            return null;
        }

        if (digits.StartsWith("84", StringComparison.Ordinal) && digits.Length >= 11)
        {
            digits = "0" + digits[2..];
        }
        else if (!digits.StartsWith('0'))
        {
            digits = "0" + digits;
        }

        return digits;
    }
}
