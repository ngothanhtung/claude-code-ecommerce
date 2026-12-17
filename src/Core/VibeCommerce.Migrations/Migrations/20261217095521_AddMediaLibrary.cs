using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261217095521_AddMediaLibrary : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "t_vibecommerce_core_media_library_items",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                FileName = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                OriginalName = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                Title = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                Alt = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                MimeType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                FileSize = table.Column<long>(type: "bigint", nullable: false),
                Source = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                CreatedById = table.Column<long>(type: "bigint", nullable: true),
                CreatedByName = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_core_media_library_items", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_core_media_library_items_CreatedOn",
            table: "t_vibecommerce_core_media_library_items",
            column: "CreatedOn");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_core_media_library_items_FileName",
            table: "t_vibecommerce_core_media_library_items",
            column: "FileName",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_core_media_library_items_Source_CreatedOn",
            table: "t_vibecommerce_core_media_library_items",
            columns: new[] { "Source", "CreatedOn" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "t_vibecommerce_core_media_library_items");
    }
}
