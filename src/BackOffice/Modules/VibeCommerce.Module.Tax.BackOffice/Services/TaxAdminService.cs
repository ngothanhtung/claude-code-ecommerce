using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Helpers;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Tax.BackOffice.ViewModels;
using VibeCommerce.Module.Tax.Models;

namespace VibeCommerce.Module.Tax.BackOffice.Services;

/// <summary>Tax classes and tax rates (by country, state/province and zip code), with CSV import/export of the rates.</summary>
public interface ITaxAdminService
{
    Task<IList<TaxClassOption>> GetTaxClasses();

    Task<TaxClassForm> GetTaxClass(long id);

    /// <summary>The class set in Tax.DefaultTaxClassId, or null.</summary>
    Task<TaxClassOption> GetDefaultTaxClass();

    Task<long> CreateTaxClass(TaxClassForm model);

    Task<Result> UpdateTaxClass(long id, TaxClassForm model);

    /// <summary>Fails when the class is still used (products, rates).</summary>
    Task<Result> DeleteTaxClass(long id);

    Task<IList<TaxRateListItem>> GetTaxRates();

    Task<TaxRateForm> GetTaxRate(long id);

    Task<long> CreateTaxRate(TaxRateForm model);

    Task<Result> UpdateTaxRate(long id, TaxRateForm model);

    Task<Result> DeleteTaxRate(long id);

    /// <summary>All rates as CSV (UTF-8 with a BOM, so Excel shows accents).</summary>
    Task<byte[]> ExportTaxRates();

    /// <summary>Adds the rates of a CSV file (states/provinces matched by name, case-insensitive).</summary>
    Task ImportTaxRates(Stream csv, bool includeHeader, string delimiter);
}

public class TaxAdminService(
    IRepository<TaxClass> taxClassRepository,
    IRepository<TaxRate> taxRateRepository,
    IRepository<StateOrProvince> stateOrProvinceRepository,
    IConfiguration configuration) : ITaxAdminService
{
    private readonly IRepository<TaxClass> _taxClassRepository = taxClassRepository;
    private readonly IRepository<TaxRate> _taxRateRepository = taxRateRepository;
    private readonly IRepository<StateOrProvince> _stateOrProvinceRepository = stateOrProvinceRepository;
    private readonly IConfiguration _configuration = configuration;

    public async Task<IList<TaxClassOption>> GetTaxClasses() =>
        await _taxClassRepository.Query().Select(x => new TaxClassOption(x.Id, x.Name)).ToListAsync();

    public Task<TaxClassForm> GetTaxClass(long id) =>
        _taxClassRepository.Query().Where(x => x.Id == id).Select(x => new TaxClassForm { Id = x.Id, Name = x.Name }).FirstOrDefaultAsync();

    public Task<TaxClassOption> GetDefaultTaxClass()
    {
        var defaultId = _configuration.GetValue<int>("Tax.DefaultTaxClassId");
        return _taxClassRepository.Query().Where(x => x.Id == defaultId).Select(x => new TaxClassOption(x.Id, x.Name)).FirstOrDefaultAsync();
    }

    public async Task<long> CreateTaxClass(TaxClassForm model)
    {
        var taxClass = new TaxClass { Name = model.Name };
        _taxClassRepository.Add(taxClass);
        await _taxClassRepository.SaveChangesAsync();
        return taxClass.Id;
    }

    public async Task<Result> UpdateTaxClass(long id, TaxClassForm model)
    {
        var taxClass = await _taxClassRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (taxClass == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        taxClass.Name = model.Name;
        await _taxClassRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> DeleteTaxClass(long id)
    {
        var taxClass = await _taxClassRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (taxClass == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        try
        {
            _taxClassRepository.Remove(taxClass);
            await _taxClassRepository.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Result.Fail($"The tax class {taxClass.Name} can't not be deleted because it is referenced by other tables");
        }

        return Result.Ok();
    }

    public async Task<IList<TaxRateListItem>> GetTaxRates() =>
        await _taxRateRepository.Query()
            .Select(x => new TaxRateListItem(x.Id, x.TaxClass.Name, x.Country.Name, x.StateOrProvince.Name, x.ZipCode, x.Rate))
            .ToListAsync();

    public Task<TaxRateForm> GetTaxRate(long id) =>
        _taxRateRepository.Query().Where(x => x.Id == id).Select(x => new TaxRateForm
        {
            Id = x.Id,
            TaxClassId = x.TaxClassId,
            CountryId = x.CountryId,
            StateOrProvinceId = x.StateOrProvinceId,
            ZipCode = x.ZipCode,
            Rate = x.Rate
        }).FirstOrDefaultAsync();

    public async Task<long> CreateTaxRate(TaxRateForm model)
    {
        var taxRate = new TaxRate();
        Apply(model, taxRate);
        _taxRateRepository.Add(taxRate);
        await _taxRateRepository.SaveChangesAsync();
        return taxRate.Id;
    }

    public async Task<Result> UpdateTaxRate(long id, TaxRateForm model)
    {
        var taxRate = await _taxRateRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (taxRate == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        Apply(model, taxRate);
        await _taxRateRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> DeleteTaxRate(long id)
    {
        var taxRate = await _taxRateRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (taxRate == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        try
        {
            _taxRateRepository.Remove(taxRate);
            await _taxRateRepository.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Result.Fail($"The tax rate {taxRate.Id} can't not be deleted because it is referenced by other tables");
        }

        return Result.Ok();
    }

    public async Task<byte[]> ExportTaxRates()
    {
        var taxRates = await _taxRateRepository.Query()
            .Select(x => new TaxRateImport
            {
                TaxClassId = x.TaxClassId,
                CountryId = x.CountryId,
                StateOrProvinceName = x.StateOrProvince.Name,
                ZipCode = x.ZipCode,
                Rate = x.Rate
            })
            .ToListAsync();

        var csv = Encoding.UTF8.GetBytes(CsvConverter.ExportCsv(taxRates));
        return [.. Encoding.UTF8.GetPreamble(), .. csv];
    }

    public async Task ImportTaxRates(Stream csv, bool includeHeader, string delimiter)
    {
        foreach (var record in CsvConverter.ReadCsvStream<TaxRateImport>(csv, includeHeader, delimiter))
        {
            var stateName = (record.StateOrProvinceName ?? string.Empty).Trim().ToLower();
            var stateOrProvince = await _stateOrProvinceRepository.Query().FirstOrDefaultAsync(x => x.Name.ToLower() == stateName);
            _taxRateRepository.Add(new TaxRate
            {
                TaxClassId = record.TaxClassId,
                CountryId = record.CountryId,
                StateOrProvince = stateOrProvince,
                ZipCode = record.ZipCode,
                Rate = record.Rate
            });
        }

        await _taxRateRepository.SaveChangesAsync();
    }

    private static void Apply(TaxRateForm model, TaxRate taxRate)
    {
        taxRate.TaxClassId = model.TaxClassId;
        taxRate.CountryId = model.CountryId;
        taxRate.StateOrProvinceId = model.StateOrProvinceId;
        taxRate.ZipCode = model.ZipCode;
        taxRate.Rate = model.Rate;
    }
}
