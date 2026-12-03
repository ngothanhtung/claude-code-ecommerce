using System.Collections.Generic;
using Microsoft.AspNetCore.Identity;
using VibeCommerce.Module.Core.ViewModels;

namespace VibeCommerce.Module.Core.FrontStoreWeb.ViewModels
{
    public class IndexViewModel
    {
        public bool HasPassword { get; set; }

        public IList<UserLoginInfo> Logins { get; set; }

        public string PhoneNumber { get; set; }

        public bool TwoFactor { get; set; }

        public bool BrowserRemembered { get; set; }

        public string FullName { get; set; }

        public string Email { get; set; }
    }
}
