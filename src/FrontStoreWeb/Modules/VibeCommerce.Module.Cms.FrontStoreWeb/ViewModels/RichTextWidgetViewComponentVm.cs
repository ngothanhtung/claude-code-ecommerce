namespace VibeCommerce.Module.Cms.FrontStoreWeb.ViewModels;

public class RichTextWidgetViewComponentVm
{
    public long Id { get; set; }

    /// <summary>Widget name (translated), or null when the title is hidden.</summary>
    public string Title { get; set; }

    /// <summary>Sanitised HTML (translated).</summary>
    public string Html { get; set; }

    public bool Wide { get; set; }

    public bool Centered { get; set; }

    public bool Highlight { get; set; }
}
