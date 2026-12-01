using System.ComponentModel.DataAnnotations;
using SimplCommerce.Module.Core.ViewModels;

namespace SimplCommerce.Module.Core.FrontStore.ViewModels
{
    public class UserInfoVm
    {
        [Required(ErrorMessage = "The {0} field is required.")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "The {0} field is required.")]
        public string Email { get; set; }
    }
}
