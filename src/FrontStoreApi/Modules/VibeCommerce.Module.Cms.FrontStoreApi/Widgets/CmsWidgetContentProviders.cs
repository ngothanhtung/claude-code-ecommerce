using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Localization;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Module.Cms.ViewModels;
using VibeCommerce.Module.Core.FrontStore.Services;
using VibeCommerce.Module.Core.FrontStoreApi.Widgets;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Cms.FrontStoreApi.Widgets;

public class CarouselWidgetContent
{
    public IList<CarouselSlideDto> Items { get; set; } = [];
}

public class CarouselSlideDto
{
    public string ImageUrl { get; set; }

    public string Caption { get; set; }

    public string SubCaption { get; set; }

    public string LinkText { get; set; }

    /// <summary>Storefront path ("/thoi-trang-nu") or absolute URL.</summary>
    public string TargetUrl { get; set; }
}

public class SpaceBarWidgetContent
{
    public IList<SpaceBarItemDto> Items { get; set; } = [];
}

public class SpaceBarItemDto
{
    public string IconHtml { get; set; }

    public string Title { get; set; }

    public string Description { get; set; }

    public string ImageUrl { get; set; }
}

public class HeroWidgetContent
{
    public string Kicker { get; set; }

    public string Title { get; set; }

    public string Description { get; set; }

    /// <summary>Absolute URL, or null when the hero has no image.</summary>
    public string ImageUrl { get; set; }

    /// <summary>The first button is the main one.</summary>
    public IList<HeroButtonDto> Buttons { get; set; } = [];
}

/// <summary>Layout of a RichTextWidget; its title is the widget name and its content the widget's <c>html</c>.</summary>
public class RichTextWidgetContent
{
    public bool ShowTitle { get; set; }

    /// <summary>"narrow" (reading width) or "wide" (page width).</summary>
    public string Width { get; set; }

    /// <summary>"left" or "center".</summary>
    public string Align { get; set; }

    /// <summary>Show the content in a tinted box.</summary>
    public bool Highlight { get; set; }
}

public class HeroButtonDto
{
    public string Text { get; set; }

    /// <summary>Storefront path ("/thoi-trang-nu") or absolute URL.</summary>
    public string Url { get; set; }
}

/// <summary>
/// CarouselWidget slides. Like the theme shop, captions go through the UI string localizer, so they can be
/// translated in the back office's translation pages.
/// </summary>
public class CarouselWidgetContentProvider(IMediaService mediaService, IStringLocalizerFactory stringLocalizerFactory) : IStoreWidgetContentProvider
{
    private readonly IMediaService _mediaService = mediaService;
    private readonly IStringLocalizer _localizer = stringLocalizerFactory.Create(null);

    public string WidgetId => "CarouselWidget";

    public object GetContent(StoreWidget widget, Func<string, string> absoluteUrl)
    {
        var slides = VibeJson.Deserialize<List<Slide>>(widget.Data) ?? [];
        var items = slides
            .Where(x => !string.IsNullOrWhiteSpace(x.Image))
            .Select(x => new CarouselSlideDto
            {
                ImageUrl = absoluteUrl(_mediaService.GetMediaUrl(x.Image)),
                Caption = Translate(x.Caption),
                SubCaption = Translate(x.SubCaption),
                LinkText = Translate(x.LinkText),
                TargetUrl = x.TargetUrl
            })
            .ToList();
        return items.Count == 0 ? null : new CarouselWidgetContent { Items = items };
    }

    private string Translate(string text) => string.IsNullOrWhiteSpace(text) ? text : _localizer[text].Value;

    private sealed class Slide
    {
        public string Image { get; set; }

        public string Caption { get; set; }

        public string SubCaption { get; set; }

        public string LinkText { get; set; }

        public string TargetUrl { get; set; }
    }
}

/// <summary>SpaceBarWidget: a strip of small icon / title / text items (delivery, returns…).</summary>
public class SpaceBarWidgetContentProvider(IMediaService mediaService, IStringLocalizerFactory stringLocalizerFactory) : IStoreWidgetContentProvider
{
    private readonly IMediaService _mediaService = mediaService;
    private readonly IStringLocalizer _localizer = stringLocalizerFactory.Create(null);

    public string WidgetId => "SpaceBarWidget";

    public object GetContent(StoreWidget widget, Func<string, string> absoluteUrl)
    {
        var settings = VibeJson.Deserialize<List<SpaceBarWidgetSetting>>(widget.Data) ?? [];
        var items = settings.Select(x => new SpaceBarItemDto
        {
            IconHtml = x.IconHtml,
            Title = string.IsNullOrWhiteSpace(x.Title) ? x.Title : _localizer[x.Title].Value,
            Description = string.IsNullOrWhiteSpace(x.Description) ? x.Description : _localizer[x.Description].Value,
            ImageUrl = string.IsNullOrEmpty(x.Image) ? null : absoluteUrl(_mediaService.GetMediaUrl(x.Image))
        }).ToList();
        return items.Count == 0 ? null : new SpaceBarWidgetContent { Items = items };
    }
}

/// <summary>
/// HeroWidget: the home page banner. Clients hide their own hero when the list contains one and render it where
/// it is placed. Texts go through the UI string localizer, like the theme shop.
/// </summary>
public class HeroWidgetContentProvider(IMediaService mediaService, IStringLocalizerFactory stringLocalizerFactory) : IStoreWidgetContentProvider
{
    private readonly IMediaService _mediaService = mediaService;
    private readonly IStringLocalizer _localizer = stringLocalizerFactory.Create(null);

    public string WidgetId => "HeroWidget";

    public object GetContent(StoreWidget widget, Func<string, string> absoluteUrl)
    {
        var setting = VibeJson.Deserialize<HeroWidgetSetting>(widget.Data);
        if (string.IsNullOrWhiteSpace(setting?.Title))
        {
            return null;
        }

        return new HeroWidgetContent
        {
            Kicker = Translate(setting.Kicker),
            Title = Translate(setting.Title),
            Description = Translate(setting.Description),
            ImageUrl = string.IsNullOrEmpty(setting.Image) ? null : absoluteUrl(_mediaService.GetMediaUrl(setting.Image)),
            Buttons = [.. (setting.Buttons ?? [])
                .Where(x => !string.IsNullOrWhiteSpace(x.Text) && !string.IsNullOrWhiteSpace(x.Url))
                .Select(x => new HeroButtonDto { Text = Translate(x.Text), Url = x.Url })]
        };
    }

    private string Translate(string text) => string.IsNullOrWhiteSpace(text) ? text : _localizer[text].Value;
}

/// <summary>RichTextWidget: layout options; the HTML itself comes in the widget's <c>html</c>, like HtmlWidget.</summary>
public class RichTextWidgetContentProvider : IStoreWidgetContentProvider
{
    public string WidgetId => "RichTextWidget";

    public object GetContent(StoreWidget widget, Func<string, string> absoluteUrl)
    {
        var setting = VibeJson.Deserialize<RichTextWidgetSetting>(widget.Data) ?? new RichTextWidgetSetting();
        return new RichTextWidgetContent
        {
            ShowTitle = setting.ShowTitle,
            Width = setting.Width == RichTextWidths.Wide ? RichTextWidths.Wide : RichTextWidths.Narrow,
            Align = setting.Align == "center" ? "center" : "left",
            Highlight = setting.Highlight
        };
    }
}
