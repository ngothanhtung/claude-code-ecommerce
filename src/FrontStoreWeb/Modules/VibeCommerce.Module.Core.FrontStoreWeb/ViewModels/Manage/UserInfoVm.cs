using System.ComponentModel.DataAnnotations;
using VibeCommerce.Module.Core.ViewModels;

namespace VibeCommerce.Module.Core.FrontStoreWeb.ViewModels
{
    public class UserInfoVm
    {
        [Required(ErrorMessage = "The {0} field is required.")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "The {0} field is required.")]
        public string Email { get; set; }
    }
}
