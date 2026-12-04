using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.BackOffice.Services;

/// <summary>Edit form of one kind of widget instance (HTML, carousel, product list…).</summary>
public interface IWidgetFormService<TForm> where TForm : WidgetFormBase, new()
{
    /// <summary>The widget instance as a form, or null.</summary>
    Task<TForm> Get(long id);

    /// <summary>Creates a widget instance and returns its id.</summary>
    Task<Result<long>> Create(TForm form);

    Task<Result> Update(long id, TForm form);
}

/// <summary>
/// Base of the widget form services: copies the fields every widget has (name, zone, publish window, order);
/// subclasses name the widget and map their own data (<see cref="WidgetInstance.Data"/> JSON or HTML).
/// </summary>
public abstract class WidgetFormService<TForm>(IRepository<WidgetInstance> widgetInstanceRepository) : IWidgetFormService<TForm>
    where TForm : WidgetFormBase, new()
{
    protected IRepository<WidgetInstance> WidgetInstanceRepository { get; } = widgetInstanceRepository;

    /// <summary>The widget's id (t_vibecommerce_core_widgets), e.g. "HtmlWidget".</summary>
    protected abstract string WidgetId { get; }

    /// <summary>Fills the form's own fields from the stored widget.</summary>
    protected abstract Task ReadData(WidgetInstance widget, TForm form);

    /// <summary>Stores the form's own fields on the widget (<paramref name="isNew"/> on create); fail to reject the form.</summary>
    protected abstract Task<Result> WriteData(TForm form, WidgetInstance widget, bool isNew);

    public async Task<TForm> Get(long id)
    {
        var widget = await WidgetInstanceRepository.Query().Include(x => x.Placements).FirstOrDefaultAsync(x => x.Id == id);
        if (widget == null)
        {
            return null;
        }

        var form = new TForm
        {
            Id = widget.Id,
            Name = widget.Name,
            WidgetCategoryId = widget.WidgetCategoryId,
            PublishStart = widget.PublishStart,
            PublishEnd = widget.PublishEnd,
            Placements = [.. widget.Placements.OrderBy(x => x.Id).Select(x => new WidgetPlacementForm { WidgetZoneId = x.WidgetZoneId, DisplayOrder = x.DisplayOrder })]
        };
        await ReadData(widget, form);
        return form;
    }

    public async Task<Result<long>> Create(TForm form)
    {
        var placements = CheckPlacements(form);
        if (!placements.Success)
        {
            return Result.Fail<long>(placements.Error);
        }

        var widget = new WidgetInstance { WidgetId = WidgetId };
        CopyCommonFields(form, widget);
        var written = await WriteData(form, widget, isNew: true);
        if (!written.Success)
        {
            return Result.Fail<long>(written.Error);
        }

        WidgetInstanceRepository.Add(widget);
        await WidgetInstanceRepository.SaveChangesAsync();
        return Result.Ok(widget.Id);
    }

    public async Task<Result> Update(long id, TForm form)
    {
        var widget = await WidgetInstanceRepository.Query().Include(x => x.Placements).FirstOrDefaultAsync(x => x.Id == id);
        if (widget == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        var placements = CheckPlacements(form);
        if (!placements.Success)
        {
            return placements;
        }

        CopyCommonFields(form, widget);
        var written = await WriteData(form, widget, isNew: false);
        if (!written.Success)
        {
            return written;
        }

        await WidgetInstanceRepository.SaveChangesAsync();
        return Result.Ok();
    }

    private static void CopyCommonFields(TForm form, WidgetInstance widget)
    {
        widget.Name = form.Name;
        widget.WidgetCategoryId = form.WidgetCategoryId is > 0 ? form.WidgetCategoryId : null;
        widget.PublishStart = form.PublishStart;
        widget.PublishEnd = form.PublishEnd;

        // Keep the rows of zones still picked (new order), drop the others, add the new zones.
        var wanted = form.Placements.ToDictionary(x => x.WidgetZoneId, x => x.DisplayOrder);
        foreach (var placement in widget.Placements.Where(x => !wanted.ContainsKey(x.WidgetZoneId)).ToList())
        {
            widget.Placements.Remove(placement);
        }

        foreach (var (zoneId, order) in wanted)
        {
            var placement = widget.Placements.FirstOrDefault(x => x.WidgetZoneId == zoneId);
            if (placement == null)
            {
                widget.Placements.Add(new WidgetPlacement { WidgetZoneId = zoneId, DisplayOrder = order });
            }
            else
            {
                placement.DisplayOrder = order;
            }
        }
    }

    /// <summary>At least one zone, each zone once.</summary>
    private static Result CheckPlacements(TForm form)
    {
        form.Placements ??= [];
        if (form.Placements.Count == 0 || form.Placements.Any(x => x.WidgetZoneId <= 0))
        {
            return Result.Fail("Choose at least one zone");
        }

        return form.Placements.Select(x => x.WidgetZoneId).Distinct().Count() == form.Placements.Count
            ? Result.Ok()
            : Result.Fail("A zone can only be picked once");
    }
}
