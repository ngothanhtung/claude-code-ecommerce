using System.Collections.Generic;

namespace VibeCommerce.Module.Core.BackOffice.ViewModels;

/// <summary>Search object of POST api/customers/grid.</summary>
public class CustomerGridFilter
{
    public string Email { get; set; }

    public string FullName { get; set; }

    /// <summary>Full name or email (the list's search box).</summary>
    public string Search { get; set; }

    /// <summary>A customer role: 2 = registered customers, 3 = guests; null = both.</summary>
    public long? RoleId { get; set; }

    public long? CustomerGroupId { get; set; }

    /// <summary>Members of any of these customer groups.</summary>
    public List<long> CustomerGroupIds { get; set; } = [];

    /// <summary>Store-local day range: "today", "7d", "30d", "90d", "12m" or "yyyy-MM-dd..yyyy-MM-dd".</summary>
    public string Created { get; set; }
}
