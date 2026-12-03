using System.ComponentModel.DataAnnotations;
using VibeCommerce.Module.Reviews.ViewModels;

namespace VibeCommerce.Module.Reviews.FrontStoreWeb.ViewModels
{
    public class ReplyForm
    {
        [Required(ErrorMessage = "The {0} field is required.")]
        public string Comment { get; set; }

        public string ReplierName { get; set; }

        public long ReviewId { get; set; }
    }
}
