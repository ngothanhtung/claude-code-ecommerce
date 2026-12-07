using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Migrations;

// Applies pending migrations to the database in ConnectionStrings:DefaultConnection.
// Run this before starting a new version of BackOfficeApi/FrontStoreWeb.
// Then loads the reference data shipped with the code, adding only missing rows: locations (countries,
// US states, Vietnamese provinces and wards) and UI strings (key catalogue + bundled translations); the first time
// after the stock ledger arrived, it also starts the reservations of open orders (OrderStockSeed).
using var db = new MigrationVibeDbContextFactory().CreateDbContext(args);
var pending = db.Database.GetPendingMigrations().ToList();
if (pending.Count == 0)
{
    Console.WriteLine("Database is up to date.");
}
else
{
    Console.WriteLine($"Applying {pending.Count} migration(s): {string.Join(", ", pending)}");
    db.Database.Migrate();
}

var locations = VibeCommerce.Module.Core.Data.LocationSeed.Apply(db);
Console.WriteLine(locations > 0 ? $"Added {locations} location row(s) (countries, states/provinces, districts)." : "Locations are up to date.");

var strings = VibeCommerce.Module.Localization.LocalizationSeed.Apply(db);
Console.WriteLine(strings > 0 ? $"Added {strings} UI string(s)." : "UI strings are up to date.");
var reservations = VibeCommerce.Module.Orders.Data.OrderStockSeed.Apply(db);
if (reservations > 0)
{
    Console.WriteLine($"Started the order reservations of the stock ledger ({reservations} row(s)).");
}

Console.WriteLine("Done.");
