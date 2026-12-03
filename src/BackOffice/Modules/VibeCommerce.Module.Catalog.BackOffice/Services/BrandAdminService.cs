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
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Catalog.ViewModels;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Catalog.BackOffice.Services;

public interface IBrandAdminService
{
    Task<IList<BrandVm>> GetAll();

    Task<BrandVm> Get(long id);

    Task<long> Create(BrandForm model);

    Task<Result> Update(long id, BrandForm model);

    Task<Result> Delete(long id);
}

public class BrandAdminService(IRepository<Brand> brandRepository, IBrandService brandService) : IBrandAdminService
{
    private readonly IRepository<Brand> _brandRepository = brandRepository;
    private readonly IBrandService _brandService = brandService;

    public async Task<IList<BrandVm>> GetAll() =>
        await _brandRepository.Query()
            .Where(x => !x.IsDeleted)
            .Select(x => new BrandVm { Id = x.Id, Name = x.Name, Slug = x.Slug, IsPublished = x.IsPublished })
            .ToListAsync();

    public Task<BrandVm> Get(long id) =>
        _brandRepository.Query().Where(x => x.Id == id)
            .Select(x => new BrandVm { Id = x.Id, Name = x.Name, Slug = x.Slug, IsPublished = x.IsPublished })
            .FirstOrDefaultAsync();

    public async Task<long> Create(BrandForm model)
    {
        var brand = new Brand { Name = model.Name, Slug = model.Slug, IsPublished = model.IsPublished };
        await _brandService.Create(brand);
        return brand.Id;
    }

    public async Task<Result> Update(long id, BrandForm model)
    {
        var brand = await _brandRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (brand == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        brand.Name = model.Name;
        brand.Slug = model.Slug;
        brand.IsPublished = model.IsPublished;
        await _brandService.Update(brand);
        return Result.Ok();
    }

    public async Task<Result> Delete(long id)
    {
        var brand = await _brandRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (brand == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        await _brandService.Delete(brand);
        return Result.Ok();
    }
}
