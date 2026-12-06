using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Core.Models;

public class User : IdentityUser<long>, IEntityWithTypedId<long>, IExtendableObject
{
    public User()
    {
        CreatedOn = DateTimeOffset.UtcNow;
        LatestUpdatedOn = DateTimeOffset.UtcNow;
    }

    public const string SettingsDataKey = "Settings";

    public Guid UserGuid { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    [StringLength(450)]
    public string FullName { get; set; }

    /// <summary>Customer, back-office staff or vendor user: decides which host the account signs in to.</summary>
    public AccountType AccountType { get; set; } = AccountType.Customer;

    /// <summary>The vendor a vendor user works for.</summary>
    public long? VendorId { get; set; }

    /// <summary>False = disabled by the store (cannot sign in; existing sessions end at their next validation).</summary>
    public bool IsActive { get; set; } = true;

    public bool IsDeleted { get; set; }

    /// <summary>Last successful sign-in (any host).</summary>
    public DateTimeOffset? LastSignedInOn { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public DateTimeOffset LatestUpdatedOn { get; set; }

    public IList<UserAddress> UserAddresses { get; set; } = [];

    public UserAddress DefaultShippingAddress { get; set; }

    public long? DefaultShippingAddressId { get; set; }

    public UserAddress DefaultBillingAddress { get; set; }

    public long? DefaultBillingAddressId { get; set; }

    [StringLength(450)]
    public string RefreshTokenHash { get; set; }

    public IList<UserRole> Roles { get; set; } = [];

    public IList<CustomerGroupUser> CustomerGroups { get; set; } = [];

    /// <summary>The affiliate who referred this customer (last affiliate link followed); tags their orders.</summary>
    public long? AffiliateId { get; set; }

    /// <summary>When the customer last followed <see cref="AffiliateId"/>'s link (start of the attribution window).</summary>
    public DateTimeOffset? AffiliateAssignedOn { get; set; }

    [StringLength(450)]
    public string Culture { get; set; }

    /// <inheritdoc />
    public string ExtensionData { get; set; }
}
