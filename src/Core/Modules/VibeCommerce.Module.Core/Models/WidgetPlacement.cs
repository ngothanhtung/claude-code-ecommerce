using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Core.Models;

/// <summary>
/// Where a widget shows: one row per zone, with the widget's order in that zone. A widget may sit in several zones
/// (same content everywhere); a zone holds a widget at most once.
/// </summary>
public class WidgetPlacement : EntityBase
{
    public long WidgetInstanceId { get; set; }

    public WidgetInstance WidgetInstance { get; set; }

    public long WidgetZoneId { get; set; }

    public WidgetZone WidgetZone { get; set; }

    /// <summary>Order within the zone (ascending).</summary>
    public int DisplayOrder { get; set; }
}
