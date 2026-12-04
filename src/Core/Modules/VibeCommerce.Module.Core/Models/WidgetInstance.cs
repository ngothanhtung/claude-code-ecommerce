using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Core.Models;

public class WidgetInstance : EntityBase
{
    public WidgetInstance()
    {
        CreatedOn = DateTimeOffset.UtcNow;
        LatestUpdatedOn = DateTimeOffset.UtcNow;
    }

    [StringLength(450)]
    public string Name { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public DateTimeOffset LatestUpdatedOn { get; set; }

    public DateTimeOffset? PublishStart { get; set; }

    public DateTimeOffset? PublishEnd { get; set; }

    [StringLength(450)]
    public string WidgetId { get; set; }

    public Widget Widget { get; set; }

    /// <summary>Back-office group (admin only), or null.</summary>
    public long? WidgetCategoryId { get; set; }

    public WidgetCategory WidgetCategory { get; set; }

    /// <summary>The zones it shows in, each with its own display order.</summary>
    public IList<WidgetPlacement> Placements { get; protected set; } = [];

    public string Data { get; set; }

    public string HtmlData { get; set; }

    /// <summary>
    /// This property cannot be used to filter again DB because it don't exist in database
    /// </summary>
    public bool IsPublished
    {
        get
        {
            return PublishStart.HasValue && PublishStart.Value < DateTimeOffset.UtcNow && (!PublishEnd.HasValue || PublishEnd.Value > DateTimeOffset.UtcNow);
        }
    }
}
