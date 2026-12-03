using System.Collections.Generic;
using VibeCommerce.Module.Cms.ViewModels;

namespace VibeCommerce.Module.Cms.FrontStoreWeb.ViewModels;

public class HeroWidgetViewComponentVm
{
    public long Id { get; set; }

    public string Kicker { get; set; }

    public string Title { get; set; }

    public string Description { get; set; }

    /// <summary>Media URL, or null when the hero has no image.</summary>
    public string ImageUrl { get; set; }

    /// <summary>Texts translated; the first is the main button.</summary>
    public IList<HeroWidgetButton> Buttons { get; set; } = [];
}
