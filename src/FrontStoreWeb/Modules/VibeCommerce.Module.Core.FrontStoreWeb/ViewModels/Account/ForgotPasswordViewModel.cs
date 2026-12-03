using System.ComponentModel.DataAnnotations;

namespace VibeCommerce.Module.Core.FrontStoreWeb.ViewModels
{
    public class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "The {0} field is required.")]
        [EmailAddress]
        public string Email { get; set; }
    }
}
