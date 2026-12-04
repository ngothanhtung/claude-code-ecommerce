using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Cms.BackOffice.ViewModels;
using VibeCommerce.Module.Cms.ViewModels;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Cms.BackOffice.Services;

/// <summary>HTML widget: sanitised HTML in <see cref="WidgetInstance.HtmlData"/>.</summary>
public class HtmlWidgetFormService(IRepository<WidgetInstance> widgetInstanceRepository) : WidgetFormService<HtmlWidgetForm>(widgetInstanceRepository)
{
    protected override string WidgetId => "HtmlWidget";

    protected override Task ReadData(WidgetInstance widget, HtmlWidgetForm form)
    {
        form.HtmlContent = widget.HtmlData;
        return Task.CompletedTask;
    }

    protected override Task<Result> WriteData(HtmlWidgetForm form, WidgetInstance widget, bool isNew)
    {
        widget.HtmlData = HtmlContent.Sanitize(form.HtmlContent);
        return Task.FromResult(Result.Ok());
    }
}

/// <summary>
/// Rich text widget: sanitised HTML in <see cref="WidgetInstance.HtmlData"/> (translated like the HTML widget), layout
/// options as JSON (<see cref="RichTextWidgetSetting"/>) in <see cref="WidgetInstance.Data"/>.
/// </summary>
public class RichTextWidgetFormService(IRepository<WidgetInstance> widgetInstanceRepository) : WidgetFormService<RichTextWidgetForm>(widgetInstanceRepository)
{
    protected override string WidgetId => "RichTextWidget";

    protected override Task ReadData(WidgetInstance widget, RichTextWidgetForm form)
    {
        var setting = VibeJson.Deserialize<RichTextWidgetSetting>(widget.Data) ?? new RichTextWidgetSetting();
        form.HtmlContent = widget.HtmlData;
        form.ShowTitle = setting.ShowTitle;
        form.Width = setting.Width;
        form.Align = setting.Align;
        form.Highlight = setting.Highlight;
        return Task.CompletedTask;
    }

    protected override Task<Result> WriteData(RichTextWidgetForm form, WidgetInstance widget, bool isNew)
    {
        var html = HtmlContent.Sanitize(form.HtmlContent);
        if (!HasContent(html))
        {
            return Task.FromResult(Result.Fail("Content is required"));
        }

        widget.HtmlData = html;
        widget.Data = VibeJson.Serialize(new RichTextWidgetSetting
        {
            ShowTitle = form.ShowTitle,
            Width = form.Width == RichTextWidths.Wide ? RichTextWidths.Wide : RichTextWidths.Narrow,
            Align = form.Align == "center" ? "center" : "left",
            Highlight = form.Highlight
        });
        return Task.FromResult(Result.Ok());
    }

    /// <summary>Text, or an image / table / rule: an editor left empty still sends <c>&lt;p&gt;&lt;/p&gt;</c>.</summary>
    private static bool HasContent(string html) =>
        !string.IsNullOrEmpty(html)
        && (Regex.IsMatch(html, @"<(img|table|hr)\b", RegexOptions.IgnoreCase)
            || !string.IsNullOrWhiteSpace(WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]*>", "")).Replace('\u00a0', ' ')));
}

/// <summary>Carousel widget: slides (image + captions + link) as JSON; a new carousel needs an image on every slide.</summary>
public class CarouselWidgetFormService(IRepository<WidgetInstance> widgetInstanceRepository, IMediaService mediaService, IMediaUploadService mediaUpload)
    : WidgetFormService<CarouselWidgetForm>(widgetInstanceRepository)
{
    private readonly IMediaService _mediaService = mediaService;
    private readonly IMediaUploadService _mediaUpload = mediaUpload;

    protected override string WidgetId => "CarouselWidget";

    protected override Task ReadData(WidgetInstance widget, CarouselWidgetForm form)
    {
        form.Items = VibeJson.Deserialize<IList<CarouselWidgetItemForm>>(widget.Data) ?? [];
        foreach (var item in form.Items)
        {
            item.ImageUrl = _mediaService.GetMediaUrl(item.Image);
        }

        return Task.CompletedTask;
    }

    protected override async Task<Result> WriteData(CarouselWidgetForm form, WidgetInstance widget, bool isNew)
    {
        if (isNew && form.Items.Any(x => x.UploadImage == null))
        {
            return Result.Fail("Images is required");
        }

        foreach (var item in form.Items.Where(x => x.UploadImage != null))
        {
            if (!isNew && !string.IsNullOrWhiteSpace(item.Image))
            {
                await _mediaService.DeleteMediaAsync(item.Image);
            }

            item.Image = await _mediaUpload.Save(item.UploadImage);
        }

        widget.Data = VibeJson.Serialize(form.Items);
        return Result.Ok();
    }
}

/// <summary>Space bar widget: a row of items (title, description, icon HTML or image) as JSON.</summary>
public class SpaceBarWidgetFormService(IRepository<WidgetInstance> widgetInstanceRepository, IMediaService mediaService, IMediaUploadService mediaUpload)
    : WidgetFormService<SpaceBarWidgetForm>(widgetInstanceRepository)
{
    private readonly IMediaService _mediaService = mediaService;
    private readonly IMediaUploadService _mediaUpload = mediaUpload;

    protected override string WidgetId => "SpaceBarWidget";

    protected override Task ReadData(WidgetInstance widget, SpaceBarWidgetForm form)
    {
        form.Items = VibeJson.Deserialize<IList<SpaceBarWidgetSetting>>(widget.Data) ?? [];
        foreach (var item in form.Items.Where(x => !string.IsNullOrEmpty(x.Image)))
        {
            item.ImageUrl = _mediaService.GetMediaUrl(item.Image);
        }

        return Task.CompletedTask;
    }

    protected override async Task<Result> WriteData(SpaceBarWidgetForm form, WidgetInstance widget, bool isNew)
    {
        foreach (var item in form.Items)
        {
            item.IconHtml = HtmlContent.Sanitize(item.IconHtml);
            if (item.UploadImage == null)
            {
                continue;
            }

            if (!isNew && !string.IsNullOrWhiteSpace(item.Image))
            {
                await _mediaService.DeleteMediaAsync(item.Image);
            }

            item.Image = await _mediaUpload.Save(item.UploadImage);
        }

        widget.Data = VibeJson.Serialize(form.Items);
        return Result.Ok();
    }
}

/// <summary>Hero widget: the home page banner (texts, one image, buttons) as JSON.</summary>
public class HeroWidgetFormService(IRepository<WidgetInstance> widgetInstanceRepository, IMediaService mediaService, IMediaUploadService mediaUpload)
    : WidgetFormService<HeroWidgetForm>(widgetInstanceRepository)
{
    private readonly IMediaService _mediaService = mediaService;
    private readonly IMediaUploadService _mediaUpload = mediaUpload;

    protected override string WidgetId => "HeroWidget";

    protected override Task ReadData(WidgetInstance widget, HeroWidgetForm form)
    {
        var setting = VibeJson.Deserialize<HeroWidgetSetting>(widget.Data) ?? new HeroWidgetSetting();
        form.Kicker = setting.Kicker;
        form.Title = setting.Title;
        form.Description = setting.Description;
        form.Image = setting.Image;
        form.ImageUrl = string.IsNullOrEmpty(setting.Image) ? null : _mediaService.GetMediaUrl(setting.Image);
        form.Buttons = setting.Buttons ?? [];
        return Task.CompletedTask;
    }

    protected override async Task<Result> WriteData(HeroWidgetForm form, WidgetInstance widget, bool isNew)
    {
        if (string.IsNullOrWhiteSpace(form.Title))
        {
            return Result.Fail("Title is required");
        }

        // The stored image name, never the one posted by the client.
        var image = isNew ? null : VibeJson.Deserialize<HeroWidgetSetting>(widget.Data)?.Image;
        if ((form.UploadImage != null || form.RemoveImage) && !string.IsNullOrWhiteSpace(image))
        {
            await _mediaService.DeleteMediaAsync(image);
            image = null;
        }

        if (form.UploadImage != null)
        {
            image = await _mediaUpload.Save(form.UploadImage);
        }

        widget.Data = VibeJson.Serialize(new HeroWidgetSetting
        {
            Kicker = form.Kicker?.Trim(),
            Title = form.Title.Trim(),
            Description = form.Description?.Trim(),
            Image = image,
            Buttons = [.. form.Buttons
                .Where(x => !string.IsNullOrWhiteSpace(x.Text) && !string.IsNullOrWhiteSpace(x.Url))
                .Select(x => new HeroWidgetButton { Text = x.Text.Trim(), Url = x.Url.Trim() })]
        });
        return Result.Ok();
    }
}
