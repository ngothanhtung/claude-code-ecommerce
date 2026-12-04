using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Module.Core.ViewModels;

namespace VibeCommerce.Module.Core.BackOffice.ViewModels;

public class WidgetFormBase
{
    public long Id { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    public string Name { get; set; }

    /// <summary>Back-office group, or null.</summary>
    public long? WidgetCategoryId { get; set; }

    public DateTimeOffset? PublishStart { get; set; }

    public DateTimeOffset? PublishEnd { get; set; }

    /// <summary>The zones the widget shows in (at least one, each zone once), with its order in each.</summary>
    public IList<WidgetPlacementForm> Placements { get; set; } = [];
}

public class WidgetPlacementForm
{
    public long WidgetZoneId { get; set; }

    public int DisplayOrder { get; set; }
}
