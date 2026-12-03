using System.Collections.Generic;

namespace VibeCommerce.Module.Core.BackOffice.ViewModels
{
    /// <summary>Search object of POST api/users/grid.</summary>
    public class UserGridFilter
    {
        public string Email { get; set; }

        public string FullName { get; set; }

        /// <summary>Full name or email (the list's search box).</summary>
        public string Search { get; set; }

        public long? RoleId { get; set; }

        public long? CustomerGroupId { get; set; }

        /// <summary>Members of any of these customer groups.</summary>
        public List<long> CustomerGroupIds { get; set; } = new List<long>();

        /// <summary>Store-local day range: "today", "7d", "30d", "90d", "12m" or "yyyy-MM-dd..yyyy-MM-dd".</summary>
        public string Created { get; set; }
    }
}
