using System;
using VibeCommerce.Module.Core.FrontStore.Services;

namespace VibeCommerce.Module.Core.FrontStoreApi.Widgets;

/// <summary>
/// Turns the settings of one widget type into the JSON a headless client renders (GET store/v1/widgets).
/// Each module that owns a widget type registers one in its ModuleInitializer, like the theme shop has one
/// view component per type.
/// </summary>
public interface IStoreWidgetContentProvider
{
    /// <summary>Widget type handled, e.g. "CarouselWidget".</summary>
    string WidgetId { get; }

    /// <summary>The widget's content, or null when there is nothing to show (e.g. its category was deleted).</summary>
    object GetContent(StoreWidget widget, Func<string, string> absoluteUrl);
}
