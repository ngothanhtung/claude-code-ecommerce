using System.Collections.Generic;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using VibeCommerce.Module.Cms.ViewModels;
using VibeCommerce.Module.Core.BackOffice.ViewModels;

namespace VibeCommerce.Module.Cms.BackOffice.ViewModels;

public class HeroWidgetForm : WidgetFormBase
{
    public string Kicker { get; set; }

    public string Title { get; set; }

    public string Description { get; set; }

    public string Image { get; set; }

    public string ImageUrl { get; set; }

    [JsonIgnore]
    public IFormFile UploadImage { get; set; }

    /// <summary>Set to drop the current image without uploading another.</summary>
    public bool RemoveImage { get; set; }

    public IList<HeroWidgetButton> Buttons { get; set; } = [];
}
