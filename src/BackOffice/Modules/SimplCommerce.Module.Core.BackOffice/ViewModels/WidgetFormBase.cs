using System;
using System.ComponentModel.DataAnnotations;
using SimplCommerce.Module.Core.ViewModels;

namespace SimplCommerce.Module.Core.BackOffice.ViewModels
{
    public class WidgetFormBase
    {
        public long Id { get; set; }

        [Required(ErrorMessage = "The {0} field is required.")]
        public string Name { get; set; }

        public long WidgetZoneId { get; set; }

        public DateTimeOffset? PublishStart { get; set; }

        public DateTimeOffset? PublishEnd { get; set; }

        public int DisplayOrder { get; set; }
    }
}
