using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261203233151_HeroWidget : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.InsertData(
            table: "t_vibecommerce_core_widgets",
            columns: new[] { "Id", "CreateUrl", "CreatedOn", "EditUrl", "IsPublished", "Name", "ViewComponentName" },
            values: new object[] { "HeroWidget", "widget-hero-create", new DateTimeOffset(new DateTime(2026, 12, 4, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "widget-hero-edit", false, "Hero Widget", "HeroWidget" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_widgets",
            keyColumn: "Id",
            keyValue: "HeroWidget");
    }
}
