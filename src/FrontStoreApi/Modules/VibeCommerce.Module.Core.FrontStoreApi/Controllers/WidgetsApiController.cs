using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Core.FrontStore.Services;
using VibeCommerce.Module.Core.FrontStoreApi.Widgets;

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

        /// <summary>HeroWidget, CarouselWidget, ProductWidget, SimpleProductWidget, CategoryWidget, SpaceBarWidget, HtmlWidget, RecentlyViewedWidget…</summary>
        public string Type { get; set; }

        /// <summary>1 HomeFeatured (below the hero), 2 HomeMainContent, 3 HomeAfterMainContent.</summary>
        public long ZoneId { get; set; }

        public int DisplayOrder { get; set; }

        /// <summary>HtmlWidget only: sanitised HTML (media URLs made absolute).</summary>
        public string Html { get; set; }

        /// <summary>
        /// Type-specific data: HeroWidget <c>{ kicker, title, description, imageUrl, buttons: [{ text, url }] }</c>
        /// (a client shows it in place of its own hero), CarouselWidget <c>{ items: [{ imageUrl, caption, subCaption, linkText, targetUrl }] }</c>,
        /// ProductWidget / SimpleProductWidget <c>{ products: ProductSummary[] }</c>, CategoryWidget
        /// <c>{ category: { id, name, slug, description, thumbnailUrl } }</c>, SpaceBarWidget
        /// <c>{ items: [{ iconHtml, title, description, imageUrl }] }</c>; null for types without data for clients.
        /// </summary>
        public object Content { get; set; }
    }

    /// <summary>
    /// Published home page widgets (managed in the back office under "Khối trang chủ"), by zone then display
    /// order. Skips widgets whose content is empty (e.g. a product widget with no products).
    /// </summary>
    [HttpGet]
    public IEnumerable<WidgetDto> List([FromQuery] long? zone)
    {
        var result = new List<WidgetDto>();
        foreach (var widget in _storeWidgetService.GetPublishedWidgets(zone))
        {
            var dto = new WidgetDto
            {
                Id = widget.Id,
                Name = widget.Name,
                Type = widget.WidgetId,
                ZoneId = widget.WidgetZoneId,
                DisplayOrder = widget.DisplayOrder
            };

            if (widget.WidgetId == "HtmlWidget")
            {
                if (string.IsNullOrWhiteSpace(widget.HtmlData))
                {
                    continue;
                }

                dto.Html = AbsoluteMediaUrls(widget.HtmlData);
            }
            else if (_providers.TryGetValue(widget.WidgetId, out var provider))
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

    /// <summary>Editor HTML links media as "/user-content/…", which a client on another origin cannot load.</summary>
    private string AbsoluteMediaUrls(string html) =>
        SiteRelativeMedia().Replace(html, m => $"{m.Groups[1].Value}=\"{AbsoluteUrl(m.Groups[2].Value)}\"");

    [GeneratedRegex("""(src|href)="(/user-content/[^"]*)""", RegexOptions.IgnoreCase)]
    private static partial Regex SiteRelativeMedia();
}
