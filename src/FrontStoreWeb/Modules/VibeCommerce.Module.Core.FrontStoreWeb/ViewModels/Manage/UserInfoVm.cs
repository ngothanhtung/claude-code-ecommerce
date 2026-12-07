using System.ComponentModel.DataAnnotations;
using VibeCommerce.Module.Core.ViewModels;

namespace VibeCommerce.Module.Core.FrontStoreWeb.ViewModels;

public class UserInfoVm
{
    [Required(ErrorMessage = "The {0} field is required.")]
    public string FullName { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    public string Email { get; set; }

    [Phone(ErrorMessage = "The {0} field is not a valid phone number.")]
    [StringLength(450, ErrorMessage = "The {0} must be at most {1} characters long.")]
    [Display(Name = "Phone number")]
    public string PhoneNumber { get; set; }
}
