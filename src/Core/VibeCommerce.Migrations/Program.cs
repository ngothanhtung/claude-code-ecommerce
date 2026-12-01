using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Migrations;

// Applies pending migrations to the database in ConnectionStrings:DefaultConnection.
// Run this before starting a new version of BackOfficeHost/FrontStoreWeb.
// Then loads the UI strings shipped with the code (key catalogue + bundled translations), adding only missing rows.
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

var strings = VibeCommerce.Module.Localization.LocalizationSeed.Apply(db);
Console.WriteLine(strings > 0 ? $"Added {strings} UI string(s)." : "UI strings are up to date.");
Console.WriteLine("Done.");
