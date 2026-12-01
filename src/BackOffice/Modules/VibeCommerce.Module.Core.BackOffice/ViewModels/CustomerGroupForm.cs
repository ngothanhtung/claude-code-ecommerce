using System.ComponentModel.DataAnnotations;
using VibeCommerce.Module.Core.ViewModels;

namespace VibeCommerce.Module.Core.BackOffice.ViewModels
{
    public class CustomerGroupForm
    {
        public long Id { get; set; }
        [Required(ErrorMessage = "The {0} field is required.")]
        public string Name { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }
    }
}
