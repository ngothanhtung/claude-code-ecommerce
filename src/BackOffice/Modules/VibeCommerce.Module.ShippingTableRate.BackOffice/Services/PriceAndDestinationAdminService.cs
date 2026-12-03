using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.ShippingTableRate.BackOffice.ViewModels;
using VibeCommerce.Module.ShippingTableRate.Models;

namespace VibeCommerce.Module.ShippingTableRate.BackOffice.Services;

/// <summary>Rows of the table-rate shipping method (destination + minimum subtotal → price).</summary>
public interface IPriceAndDestinationAdminService
{
    Task<IList<PriceAndDestinationForm>> GetAll();

    Task<PriceAndDestinationForm> Get(long id);

    /// <summary>Creates the row and returns it as saved.</summary>
    Task<PriceAndDestinationForm> Create(PriceAndDestinationForm model);

    /// <summary>Updates the row and returns it as saved, or null when there is no such row.</summary>
    Task<PriceAndDestinationForm> Update(long id, PriceAndDestinationForm model);

    Task<Result> Delete(long id);
}

public class PriceAndDestinationAdminService(IRepository<PriceAndDestination> priceAndDestinationRepository) : IPriceAndDestinationAdminService
{
    private readonly IRepository<PriceAndDestination> _priceAndDestinationRepository = priceAndDestinationRepository;

    public async Task<IList<PriceAndDestinationForm>> GetAll() => await Project(_priceAndDestinationRepository.Query()).ToListAsync();

    public Task<PriceAndDestinationForm> Get(long id) => Project(_priceAndDestinationRepository.Query().Where(x => x.Id == id)).FirstOrDefaultAsync();

    public async Task<PriceAndDestinationForm> Create(PriceAndDestinationForm model)
    {
        var row = new PriceAndDestination();
        Apply(model, row);
        _priceAndDestinationRepository.Add(row);
        await _priceAndDestinationRepository.SaveChangesAsync();
        return await Get(row.Id);
    }

    public async Task<PriceAndDestinationForm> Update(long id, PriceAndDestinationForm model)
    {
        var row = await _priceAndDestinationRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (row == null)
        {
            return null;
        }

        Apply(model, row);
        await _priceAndDestinationRepository.SaveChangesAsync();
        return await Get(row.Id);
    }

    public async Task<Result> Delete(long id)
    {
        var row = await _priceAndDestinationRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (row == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        _priceAndDestinationRepository.Remove(row);
        await _priceAndDestinationRepository.SaveChangesAsync();
        return Result.Ok();
    }

    private static void Apply(PriceAndDestinationForm model, PriceAndDestination row)
    {
        row.CountryId = model.CountryId;
        row.StateOrProvinceId = model.StateOrProvinceId;
        row.DistrictId = model.DistrictId;
        row.ZipCode = model.ZipCode;
        row.MinOrderSubtotal = model.MinOrderSubtotal;
        row.ShippingPrice = model.ShippingPrice;
        row.Note = model.Note;
    }

    private static IQueryable<PriceAndDestinationForm> Project(IQueryable<PriceAndDestination> query) =>
        query.Select(x => new PriceAndDestinationForm
        {
            Id = x.Id,
            CountryId = x.CountryId,
            CountryName = x.Country.Name,
            StateOrProvinceId = x.StateOrProvinceId,
            StateOrProvinceName = x.StateOrProvince.Name,
            DistrictId = x.DistrictId,
            DistrictName = x.District.Name,
            ZipCode = x.ZipCode,
            MinOrderSubtotal = x.MinOrderSubtotal,
            ShippingPrice = x.ShippingPrice,
            Note = x.Note
        });
}
