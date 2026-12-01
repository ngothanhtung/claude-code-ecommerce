using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using SimplCommerce.Migrations;

// Applies pending migrations to the database in ConnectionStrings:DefaultConnection.
// Run this before starting a new version of BackOfficeHost/FrontStoreWeb.
using var db = new MigrationSimplDbContextFactory().CreateDbContext(args);
var pending = db.Database.GetPendingMigrations().ToList();
if (pending.Count == 0)
{
    Console.WriteLine("Database is up to date.");
    return;
}

Console.WriteLine($"Applying {pending.Count} migration(s): {string.Join(", ", pending)}");
db.Database.Migrate();
Console.WriteLine("Done.");
