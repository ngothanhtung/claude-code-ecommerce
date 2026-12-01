using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Infrastructure.Localization
{
    public class Culture : EntityBaseWithTypedId<string>
    {
        public Culture(string id)
        {
            Id = id;
        }

        [Required(ErrorMessage = "The {0} field is required.")]
        [StringLength(450)]
        public string Name { get; set; }

        /// <summary>Disabled languages keep their translations but are not offered to shoppers (no switcher entry, no URL prefix).</summary>
        public bool IsEnabled { get; set; } = true;

        public IList<Resource> Resources { get; set; }
    }
}