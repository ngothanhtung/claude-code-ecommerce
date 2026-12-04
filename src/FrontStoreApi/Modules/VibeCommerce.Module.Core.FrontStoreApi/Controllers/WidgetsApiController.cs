using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Core.FrontStore.Services;
using VibeCommerce.Module.Core.FrontStoreApi.Widgets;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.FrontStoreApi.Controllers;

[Route(Prefix + "/widgets")]
public partial class WidgetsApiController(IStoreWidgetService storeWidgetService, IEnumerable<IStoreWidgetContentProvider> providers) : StoreApiControllerBase
{
    private readonly IStoreWidgetService _storeWidgetService = storeWidgetService;
    private readonly Dictionary<string, IStoreWidgetContentProvider> _providers = providers
        .GroupBy(x => x.WidgetId)
        .ToDictionary(g => g.Key, g => g.Last());

    public class WidgetDto
    {
        public long Id { get; set; }

        /// <summary>Title of the widget (product widgets show it above their products).</summary>
        public string Name { get; set; }

        /// <summary>HeroWidget, CarouselWidget, ProductWidget, SimpleProductWidget, CategoryWidget, SpaceBarWidget, HtmlWidget, RichTextWidget, RecentlyViewedWidget…</summary>
        public string Type { get; set; }

        /// <summary>
        /// Key of the widget zone: home-featured (top of the home page), home-main, home-after-main, category-top,
        /// category-bottom, product-after-details, cart-bottom, footer-top (every page), or a zone of a theme.
        /// </summary>
        public string Zone { get; set; }

        /// <summary>Numeric id of the zone (1 home-featured, 2 home-main, 3 home-after-main…); prefer <see cref="Zone"/>.</summary>
        public long ZoneId { get; set; }

        public int DisplayOrder { get; set; }

        /// <summary>HtmlWidget and RichTextWidget: sanitised HTML (media URLs made absolute).</summary>
        public string Html { get; set; }

        /// <summary>
        /// Type-specific data: HeroWidget <c>{ kicker, title, description, imageUrl, buttons: [{ text, url }] }</c>
        /// (a client shows it in place of its own hero), CarouselWidget <c>{ items: [{ imageUrl, caption, subCaption, linkText, targetUrl }] }</c>,
        /// ProductWidget / SimpleProductWidget <c>{ products: ProductSummary[] }</c>, CategoryWidget
        /// <c>{ category: { id, name, slug, description, thumbnailUrl } }</c>, SpaceBarWidget
        /// <c>{ items: [{ iconHtml, title, description, imageUrl }] }</c>, RichTextWidget <c>{ showTitle, width: "narrow"|"wide",
        /// align: "left"|"center", highlight }</c> (title = <c>name</c>, content in <c>html</c>); null for types without data for clients.
        /// </summary>
        public object Content { get; set; }
    }

    /// <summary>
    /// Published widgets (managed in the back office under "Widget"), by zone then display order. <c>zone</c>
    /// takes one or more zone keys separated by commas (e.g. <c>home-featured,home-main</c>); without it, every
    /// zone. Skips widgets whose content is empty (e.g. a product widget with no products).
    /// </summary>
    [HttpGet]
    public IEnumerable<WidgetDto> List([FromQuery] string zone)
    {
        var keys = (zone ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(ZoneKey)
            .ToArray();
        var result = new List<WidgetDto>();
        foreach (var widget in _storeWidgetService.GetPublishedWidgets(keys))
        {
            var dto = new WidgetDto
            {
                Id = widget.Id,
                Name = widget.Name,
                Type = widget.WidgetId,
                Zone = widget.WidgetZoneKey,
                ZoneId = widget.WidgetZoneId,
                DisplayOrder = widget.DisplayOrder
            };

            if (HtmlWidgetTypes.Contains(widget.WidgetId))
            {
                if (string.IsNullOrWhiteSpace(widget.HtmlData))
                {
                    continue;
                }

                dto.Html = AbsoluteMediaUrls(widget.HtmlData);
            }

            if (_providers.TryGetValue(widget.WidgetId, out var provider))
            {
                dto.Content = provider.GetContent(widget, AbsoluteUrl);
                if (dto.Content == null)
                {
                    continue;
                }
            }

            result.Add(dto);
        }

        return result;
    }

    /// <summary>Types whose content is HTML from the editor (<see cref="WidgetDto.Html"/>; skipped when empty).</summary>
    private static readonly HashSet<string> HtmlWidgetTypes = ["HtmlWidget", "RichTextWidget"];

    /// <summary>The first clients used numeric zone ids (1–3, seeded with these keys); keys are lower case.</summary>
    private static string ZoneKey(string zone) => zone switch
    {
        "1" => WidgetZoneKeys.HomeFeatured,
        "2" => WidgetZoneKeys.HomeMain,
        "3" => WidgetZoneKeys.HomeAfterMain,
        _ => zone.ToLowerInvariant()
    };

    /// <summary>Editor HTML links media as "/user-content/…", which a client on another origin cannot load.</summary>
    private string AbsoluteMediaUrls(string html) =>
        SiteRelativeMedia().Replace(html, m => $"{m.Groups[1].Value}=\"{AbsoluteUrl(m.Groups[2].Value)}\"");

    [GeneratedRegex("""(src|href)="(/user-content/[^"]*)""", RegexOptions.IgnoreCase)]
    private static partial Regex SiteRelativeMedia();
}
