namespace VibeCommerce.Module.Cms.ViewModels;

/// <summary>
/// Layout of a RichTextWidget, stored as JSON in <c>WidgetInstance.Data</c>; the content itself is sanitised HTML in
/// <c>HtmlData</c> (translated like other widget content). The title shown is the widget's name.
/// </summary>
public class RichTextWidgetSetting
{
    /// <summary>Show the widget name as the section heading.</summary>
    public bool ShowTitle { get; set; }

    /// <summary><see cref="RichTextWidths.Narrow"/> (comfortable reading width) or <see cref="RichTextWidths.Wide"/> (the page width).</summary>
    public string Width { get; set; } = RichTextWidths.Narrow;

    /// <summary>Text alignment of the block: "left" or "center".</summary>
    public string Align { get; set; } = "left";

    /// <summary>Show the content in a tinted box.</summary>
    public bool Highlight { get; set; }
}

public static class RichTextWidths
{
    public const string Narrow = "narrow";
    public const string Wide = "wide";
}
