using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using VibeCommerce.Module.Cms.ViewModels;

namespace VibeCommerce.Module.Cms.BackOffice.ViewModels
{
    public class CarouselWidgetItemForm
    {
        public string Image { get; set; }

        public string ImageUrl { get; set; }

        [JsonIgnore]
        public IFormFile UploadImage { get; set; }

        public string Caption { get; set; }

        public string SubCaption { get; set; }

        public string LinkText { get; set; }

        public string TargetUrl { get; set; }
    }
}
