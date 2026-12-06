using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261206140929_StaffSecurityAndAuditLog : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "LastSignedInOn",
            table: "t_vibecommerce_core_users",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_core_audit_logs",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<long>(type: "bigint", nullable: true),
                UserEmail = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                Action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                EntityType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                EntityId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                Request = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                StatusCode = table.Column<int>(type: "integer", nullable: true),
                IpAddress = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_core_audit_logs", x => x.Id);
            });

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_core_users",
            keyColumn: "Id",
            keyValue: 2L,
            column: "LastSignedInOn",
            value: null);

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_core_users",
            keyColumn: "Id",
            keyValue: 10L,
            columns: new[] { "LastSignedInOn", "LockoutEnabled" },
            values: new object[] { null, true });

        // Staff and vendor accounts get the sign-in lockout (5 wrong passwords = 5 minutes); deleted ones keep their own lock.
        migrationBuilder.Sql("""UPDATE t_vibecommerce_core_users SET "LockoutEnabled" = TRUE WHERE "AccountType" <> 1 AND NOT "IsDeleted";""");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_core_audit_logs_CreatedOn",
            table: "t_vibecommerce_core_audit_logs",
            column: "CreatedOn");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_core_audit_logs_UserId_CreatedOn",
            table: "t_vibecommerce_core_audit_logs",
            columns: new[] { "UserId", "CreatedOn" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "t_vibecommerce_core_audit_logs");

        migrationBuilder.DropColumn(
            name: "LastSignedInOn",
            table: "t_vibecommerce_core_users");

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_core_users",
            keyColumn: "Id",
            keyValue: 10L,
            column: "LockoutEnabled",
            value: false);
    }
}
