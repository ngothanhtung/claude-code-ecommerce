using System.ComponentModel.DataAnnotations;
using SimplCommerce.Module.Reviews.ViewModels;

namespace SimplCommerce.Module.Reviews.FrontStore.ViewModels
{
    public class ReplyForm
    {
        [Required(ErrorMessage = "The {0} field is required.")]
        public string Comment { get; set; }

        public string ReplierName { get; set; }

        public long ReviewId { get; set; }
    }
}
