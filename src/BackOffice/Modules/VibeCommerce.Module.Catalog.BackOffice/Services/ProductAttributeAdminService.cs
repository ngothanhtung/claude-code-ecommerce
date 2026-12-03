using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Catalog.BackOffice.ViewModels;
using VibeCommerce.Module.Catalog.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Catalog.ViewModels;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Catalog.BackOffice.Services;
/// <summary>Product attributes and their groups, product options (Color, Size…) and product templates (sets of attributes).</summary>
public interface IProductAttributeAdminService
{
    Task<IList<ProductAttributeListItem>> GetAttributes();

    Task<ProductAttributeFormVm> GetAttribute(long id);

    Task CreateAttribute(ProductAttributeFormVm model);

    Task<Result> UpdateAttribute(long id, ProductAttributeFormVm model);

    /// <summary>Fails while products or templates use the attribute.</summary>
    Task<Result> DeleteAttribute(long id);

    Task<IList<ProductAttributeGroupFormVm>> GetGroups();

    Task<ProductAttributeGroupFormVm> GetGroup(long id);

    Task CreateGroup(ProductAttributeGroupFormVm model);

    Task<Result> UpdateGroup(long id, ProductAttributeGroupFormVm model);

    Task<Result> DeleteGroup(long id);

    Task<IList<Option<long>>> GetOptions();

    Task<ProductOptionFormVm> GetOption(long id);

    Task CreateOption(ProductOptionFormVm model);

    Task<Result> UpdateOption(long id, ProductOptionFormVm model);

    Task<Result> DeleteOption(long id);

    Task<IList<Option<long>>> GetTemplates();

    Task<ProductTemplateFrom> GetTemplate(long id);

    Task CreateTemplate(ProductTemplateFrom model);

    Task<Result> UpdateTemplate(long id, ProductTemplateFrom model);

    Task<Result> DeleteTemplate(long id);
}

public class ProductAttributeAdminService(
    IRepository<ProductAttribute> attributeRepository,
    IRepository<ProductAttributeGroup> groupRepository,
    IRepository<ProductOption> optionRepository,
    IRepository<ProductTemplate> templateRepository,
    IProductTemplateProductAttributeRepository templateAttributeRepository) : IProductAttributeAdminService
{
    private readonly IRepository<ProductAttribute> _attributeRepository = attributeRepository;
    private readonly IRepository<ProductAttributeGroup> _groupRepository = groupRepository;
    private readonly IRepository<ProductOption> _optionRepository = optionRepository;
    private readonly IRepository<ProductTemplate> _templateRepository = templateRepository;
    private readonly IProductTemplateProductAttributeRepository _templateAttributeRepository = templateAttributeRepository;

    public async Task<IList<ProductAttributeListItem>> GetAttributes() =>
        await _attributeRepository.Query().Select(x => new ProductAttributeListItem(x.Id, x.Name, x.Group.Name)).ToListAsync();

    public Task<ProductAttributeFormVm> GetAttribute(long id) =>
        _attributeRepository.Query().Where(x => x.Id == id)
            .Select(x => new ProductAttributeFormVm { Id = x.Id, Name = x.Name, GroupId = x.GroupId })
            .FirstOrDefaultAsync();

    public async Task CreateAttribute(ProductAttributeFormVm model)
    {
        _attributeRepository.Add(new ProductAttribute { Name = model.Name, GroupId = model.GroupId });
        await _attributeRepository.SaveChangesAsync();
    }

    public async Task<Result> UpdateAttribute(long id, ProductAttributeFormVm model)
    {
        var attribute = await _attributeRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (attribute == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        attribute.Name = model.Name;
        attribute.GroupId = model.GroupId;
        await _attributeRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> DeleteAttribute(long id) =>
        await Delete(_attributeRepository, id, x => $"The attribute {x.Name} can't not be deleted because it is used by products or templates");

    public async Task<IList<ProductAttributeGroupFormVm>> GetGroups() =>
        await _groupRepository.Query().Select(x => new ProductAttributeGroupFormVm { Id = x.Id, Name = x.Name }).ToListAsync();

    public Task<ProductAttributeGroupFormVm> GetGroup(long id) =>
        _groupRepository.Query().Where(x => x.Id == id).Select(x => new ProductAttributeGroupFormVm { Id = x.Id, Name = x.Name }).FirstOrDefaultAsync();

    public async Task CreateGroup(ProductAttributeGroupFormVm model)
    {
        _groupRepository.Add(new ProductAttributeGroup { Name = model.Name });
        await _groupRepository.SaveChangesAsync();
    }

    public async Task<Result> UpdateGroup(long id, ProductAttributeGroupFormVm model)
    {
        var group = await _groupRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (group == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        group.Name = model.Name;
        await _groupRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> DeleteGroup(long id) =>
        await Delete(_groupRepository, id, x => $"The attribute group {x.Name} can't not be deleted because it still has attributes");

    public async Task<IList<Option<long>>> GetOptions() =>
        await _optionRepository.Query().Select(x => new Option<long>(x.Id, x.Name)).ToListAsync();

    public Task<ProductOptionFormVm> GetOption(long id) =>
        _optionRepository.Query().Where(x => x.Id == id).Select(x => new ProductOptionFormVm { Id = x.Id, Name = x.Name }).FirstOrDefaultAsync();

    public async Task CreateOption(ProductOptionFormVm model)
    {
        _optionRepository.Add(new ProductOption { Name = model.Name });
        await _optionRepository.SaveChangesAsync();
    }

    public async Task<Result> UpdateOption(long id, ProductOptionFormVm model)
    {
        var option = await _optionRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (option == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        option.Name = model.Name;
        await _optionRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> DeleteOption(long id) =>
        await Delete(_optionRepository, id, x => $"The option {x.Name} can't not be deleted because it is used by products");

    public async Task<IList<Option<long>>> GetTemplates() =>
        await _templateRepository.Query().Select(x => new Option<long>(x.Id, x.Name)).ToListAsync();

    public async Task<ProductTemplateFrom> GetTemplate(long id)
    {
        var template = await _templateRepository.Query()
            .Include(x => x.ProductAttributes).ThenInclude(x => x.ProductAttribute).ThenInclude(x => x.Group)
            .FirstOrDefaultAsync(x => x.Id == id);
        return template == null ? null : new ProductTemplateFrom
        {
            Id = template.Id,
            Name = template.Name,
            Attributes = [.. template.ProductAttributes.Select(x => new ProductAttributeVm
            {
                Id = x.ProductAttributeId,
                Name = x.ProductAttribute.Name,
                GroupName = x.ProductAttribute.Group.Name
            })]
        };
    }

    public async Task CreateTemplate(ProductTemplateFrom model)
    {
        var template = new ProductTemplate { Name = model.Name };
        foreach (var attribute in model.Attributes)
        {
            template.AddAttribute(attribute.Id);
        }

        _templateRepository.Add(template);
        await _templateRepository.SaveChangesAsync();
    }

    public async Task<Result> UpdateTemplate(long id, ProductTemplateFrom model)
    {
        var template = await _templateRepository.Query().Include(x => x.ProductAttributes).FirstOrDefaultAsync(x => x.Id == id);
        if (template == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        template.Name = model.Name;
        foreach (var attribute in model.Attributes.Where(a => template.ProductAttributes.All(x => x.ProductAttributeId != a.Id)))
        {
            template.AddAttribute(attribute.Id);
        }

        var keptIds = model.Attributes.Select(x => x.Id).ToHashSet();
        foreach (var removed in template.ProductAttributes.Where(x => !keptIds.Contains(x.ProductAttributeId)).ToList())
        {
            removed.ProductTemplate = null;
            _templateAttributeRepository.Remove(removed);
        }

        await _templateRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> DeleteTemplate(long id) =>
        await Delete(_templateRepository, id, x => $"The template {x.Name} can't not be deleted");

    private static async Task<Result> Delete<T>(IRepository<T> repository, long id, Func<T, string> inUseMessage) where T : VibeCommerce.Infrastructure.Models.EntityBase
    {
        var entity = await repository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        try
        {
            repository.Remove(entity);
            await repository.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Result.Fail(inUseMessage(entity));
        }

        return Result.Ok();
    }
}
