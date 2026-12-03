using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Contacts.BackOffice.ViewModels;
using VibeCommerce.Module.Contacts.Models;
using VibeCommerce.Module.Core.BackOffice.Services;

namespace VibeCommerce.Module.Contacts.BackOffice.Services;

/// <summary>Messages sent from the storefront contact form, and the contact areas (topics) they are filed under.</summary>
public interface IContactAdminService
{
    SmartTableResult<ContactListItem> GetGrid(SmartTableParam param);

    Task<ContactForm> Get(long id);

    /// <summary>Soft-deletes a message.</summary>
    Task<Result> Delete(long id);

    Task<IList<ContactAreaListItem>> GetAreas();

    Task<ContactAreaForm> GetArea(long id);

    Task<long> CreateArea(ContactAreaForm model);

    Task<Result> UpdateArea(long id, ContactAreaForm model);

    /// <summary>Soft-deletes an area.</summary>
    Task<Result> DeleteArea(long id);

    Task<ContactAreaTranslationForm> GetAreaTranslation(long id, string culture);

    Task<Result> SaveAreaTranslation(long id, string culture, ContactAreaTranslationForm model);
}

public class ContactAdminService(
    IRepository<Contact> contactRepository,
    IRepository<ContactArea> contactAreaRepository,
    ITranslationAdminService translations) : IContactAdminService
{
    private readonly IRepository<Contact> _contactRepository = contactRepository;
    private readonly IRepository<ContactArea> _contactAreaRepository = contactAreaRepository;
    private readonly ITranslationAdminService _translations = translations;

    public SmartTableResult<ContactListItem> GetGrid(SmartTableParam param)
    {
        var query = _contactRepository.Query().Where(x => !x.IsDeleted);

        var search = param.ReadFilter<ContactGridSearch>();
        if (!string.IsNullOrWhiteSpace(search.FullName))
        {
            query = query.WhereContainsText(x => x.FullName, search.FullName);
        }

        if (search.ContactAreaId is { } contactAreaId)
        {
            query = query.Where(x => x.ContactArea.Id == contactAreaId);
        }

        if (search.CreatedOn?.Before is { } before)
        {
            query = query.Where(x => x.CreatedOn <= before);
        }

        if (search.CreatedOn?.After is { } after)
        {
            query = query.Where(x => x.CreatedOn >= after);
        }

        return query.ToSmartTableResult(param, x => new ContactListItem(x.Id, x.FullName, x.ContactArea.Name, x.CreatedOn, x.Content));
    }

    public async Task<ContactForm> Get(long id)
    {
        var contact = await _contactRepository.Query().Include(x => x.ContactArea).FirstOrDefaultAsync(x => x.Id == id);
        return contact == null ? null : new ContactForm
        {
            FullName = contact.FullName,
            PhoneNumber = contact.PhoneNumber,
            EmailAddress = contact.EmailAddress,
            Address = contact.Address,
            Content = contact.Content,
            CreatedOn = contact.CreatedOn,
            ContactArea = contact.ContactArea.Name
        };
    }

    public async Task<Result> Delete(long id)
    {
        var contact = await _contactRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (contact == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        contact.IsDeleted = true;
        await _contactRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<IList<ContactAreaListItem>> GetAreas() =>
        await _contactAreaRepository.Query().Where(x => !x.IsDeleted).Select(x => new ContactAreaListItem(x.Id, x.Name, x.IsDeleted)).ToListAsync();

    public async Task<ContactAreaForm> GetArea(long id) =>
        await _contactAreaRepository.Query().Where(x => x.Id == id).Select(x => new ContactAreaForm { Id = x.Id, Name = x.Name }).FirstOrDefaultAsync();

    public async Task<long> CreateArea(ContactAreaForm model)
    {
        var area = new ContactArea { Name = model.Name };
        _contactAreaRepository.Add(area);
        await _contactAreaRepository.SaveChangesAsync();
        return area.Id;
    }

    public async Task<Result> UpdateArea(long id, ContactAreaForm model)
    {
        var area = await _contactAreaRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (area == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        area.Name = model.Name;
        await _contactAreaRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> DeleteArea(long id)
    {
        var area = await _contactAreaRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (area == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        area.IsDeleted = true;
        await _contactAreaRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<ContactAreaTranslationForm> GetAreaTranslation(long id, string culture)
    {
        var area = await _contactAreaRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (area == null)
        {
            return null;
        }

        var translated = await _translations.Get(nameof(ContactArea), id, culture);
        return new ContactAreaTranslationForm
        {
            DefaultCultureName = area.Name,
            Name = translated.Or(nameof(ContactArea.Name), area.Name)
        };
    }

    public async Task<Result> SaveAreaTranslation(long id, string culture, ContactAreaTranslationForm model)
    {
        if (!await _contactAreaRepository.Query().AnyAsync(x => x.Id == id))
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        await _translations.Save(nameof(ContactArea), id, culture, new Dictionary<string, string> { [nameof(ContactArea.Name)] = model.Name });
        return Result.Ok();
    }
}
