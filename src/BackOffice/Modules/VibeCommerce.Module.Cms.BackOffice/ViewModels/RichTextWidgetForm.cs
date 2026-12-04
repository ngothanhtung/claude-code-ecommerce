using VibeCommerce.Module.Core.BackOffice.ViewModels;

namespace VibeCommerce.Module.Cms.BackOffice.ViewModels;

/// <summary>Free content written in the rich text editor, with a few layout options (<see cref="Cms.ViewModels.RichTextWidgetSetting"/>).</summary>
public class RichTextWidgetForm : WidgetFormBase
{
    public string HtmlContent { get; set; }

    public bool ShowTitle { get; set; }

    /// <summary>"narrow" or "wide".</summary>
    public string Width { get; set; }

    /// <summary>"left" or "center".</summary>
    public string Align { get; set; }

    public bool Highlight { get; set; }
}
