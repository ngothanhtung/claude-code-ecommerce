using System.Collections.Generic;

namespace VibeCommerce.Module.Cms.ViewModels;

/// <summary>
/// Data of a HeroWidget (JSON in <c>WidgetInstance.Data</c>): the big banner at the top of the home page. When
/// one is published, the storefronts hide their built-in hero and show it where it is placed (zone
/// HomeFeatured, order 0 = the hero's place). Texts go through the UI string localizer, like carousel captions.
/// </summary>
public class HeroWidgetSetting
{
    /// <summary>Small line above the title (store name, season…).</summary>
    public string Kicker { get; set; }

    public string Title { get; set; }

    public string Description { get; set; }

    /// <summary>Media file name (IMediaService).</summary>
    public string Image { get; set; }

    /// <summary>The first button is the main one, the others are outlined.</summary>
    public IList<HeroWidgetButton> Buttons { get; set; } = [];
}

public class HeroWidgetButton
{
    public string Text { get; set; }

    /// <summary>Storefront path ("/thoi-trang-nu", "/search?query=") or absolute URL.</summary>
    public string Url { get; set; }
}
