using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.Data;

/// <summary>
/// Loads the location reference data shipped with the code (embedded Data/Locations/*.json):
/// every country (billing/shipping disabled: enable the ones you sell to in the back office), the US states,
/// and the Vietnamese provinces (StateOrProvince) with their wards/communes (District), whose ids are the
/// official codes (province "79" = Id 79, ward "26734" = Id 26734). Only missing rows are added, so edits made
/// in the back office are kept. Run by the migrator.
/// </summary>
public static class LocationSeed
{
    private const string ResourcePrefix = "VibeCommerce.Module.Core.Locations.";

    /// <summary>Adds missing countries, states/provinces and districts; returns how many rows were added.</summary>
    public static int Apply(DbContext db)
    {
        var added = AddCountries(db) + AddVietnam(db);
        if (added > 0)
        {
            db.SaveChanges();
        }

        // Vietnamese rows have explicit ids: move the identity sequences past them before adding rows with generated ids.
        MoveSequencePastMaxId<StateOrProvince>(db);
        MoveSequencePastMaxId<District>(db);

        var states = AddUsStates(db);
        if (states > 0)
        {
            db.SaveChanges();
        }

        return added + states;
    }

    private static int AddCountries(DbContext db)
    {
        var existing = db.Set<Country>().Select(x => x.Id).ToList().ToHashSet(StringComparer.OrdinalIgnoreCase);
        var added = 0;
        foreach (var country in Load<List<CountryRow>>("countries.json").Where(x => !existing.Contains(x.Id)))
        {
            db.Set<Country>().Add(new Country(country.Id)
            {
                Name = country.Name,
                Code3 = country.Code3,
                IsCityEnabled = country.IsCityEnabled,
                IsZipCodeEnabled = country.IsZipCodeEnabled,
                IsDistrictEnabled = country.IsDistrictEnabled
            });
            added++;
        }

        return added;
    }

    private static int AddUsStates(DbContext db) => AddStatesByName(db, "US", Load<List<StateRow>>("states-US.json"));

    // Matched by name: codes are not unique (the four "Armed Forces" regions share AE).
    private static int AddStatesByName(DbContext db, string countryId, IEnumerable<StateRow> states)
    {
        if (!CountryExists(db, countryId))
        {
            return 0;
        }

        var existing = db.Set<StateOrProvince>().Where(x => x.CountryId == countryId)
            .Select(x => x.Name).ToList().ToHashSet(StringComparer.OrdinalIgnoreCase);
        var added = 0;
        foreach (var state in states.Where(x => existing.Add(x.Name)))
        {
            db.Set<StateOrProvince>().Add(new StateOrProvince { CountryId = countryId, Code = state.Code, Name = state.Name });
            added++;
        }

        return added;
    }

    private static int AddVietnam(DbContext db)
    {
        if (!CountryExists(db, "VN"))
        {
            return 0;
        }

        var units = Load<VietnamUnits>("vn-units.json");
        var provinceIds = db.Set<StateOrProvince>().Select(x => x.Id).ToList().ToHashSet();
        var districtIds = db.Set<District>().Select(x => x.Id).ToList().ToHashSet();
        var added = 0;
        foreach (var province in units.Provinces)
        {
            var id = Id(province.Code);
            if (provinceIds.Add(id))
            {
                db.Set<StateOrProvince>().Add(new StateOrProvince(id) { CountryId = "VN", Code = province.Code, Name = province.Name, Type = province.Type });
                added++;
            }
        }

        foreach (var ward in units.Wards)
        {
            var id = Id(ward.Code);
            var provinceId = Id(ward.Province);
            // Skip wards whose province is missing (deleted in the back office) or whose id is already used.
            if (provinceIds.Contains(provinceId) && districtIds.Add(id))
            {
                db.Set<District>().Add(new District(id) { StateOrProvinceId = provinceId, Name = ward.Name, Type = ward.Type });
                added++;
            }
        }

        return added;
    }

    private static bool CountryExists(DbContext db, string countryId) => db.Set<Country>().Any(x => x.Id == countryId);

    private static long Id(string code) => long.Parse(code, CultureInfo.InvariantCulture);

    private static void MoveSequencePastMaxId<TEntity>(DbContext db)
    {
        // The table name comes from the EF model, not from input.
        var table = db.Model.FindEntityType(typeof(TEntity))!.GetTableName();
        var sql = $"SELECT setval(pg_get_serial_sequence('\"{table}\"', 'Id'), (SELECT COALESCE(MAX(\"Id\"), 1) FROM \"{table}\"))";
        db.Database.ExecuteSqlRaw(sql);
    }

    private static T Load<T>(string file)
    {
        using var stream = typeof(LocationSeed).Assembly.GetManifestResourceStream(ResourcePrefix + file)
            ?? throw new InvalidOperationException($"Embedded resource {ResourcePrefix}{file} not found.");
        return JsonSerializer.Deserialize<T>(stream)!;
    }

    private sealed record CountryRow(string Id, string Name, string Code3, bool IsCityEnabled, bool IsZipCodeEnabled, bool IsDistrictEnabled);

    private sealed record StateRow(string Code, string Name);

    private sealed record VietnamUnits(string Version, string Decree, List<UnitRow> Provinces, List<UnitRow> Wards);

    private sealed record UnitRow(string Code, string Name, string Type, string Province);
}
