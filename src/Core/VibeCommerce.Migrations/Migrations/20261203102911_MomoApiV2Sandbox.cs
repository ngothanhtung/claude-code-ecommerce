using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261203102911_MomoApiV2Sandbox : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.UpdateData(
            table: "t_vibecommerce_payments_payment_providers",
            keyColumn: "Id",
            keyValue: "MomoPayment",
            column: "AdditionalSettings",
            value: "{\"IsSandbox\":true,\"PartnerCode\":\"MOMO\",\"AccessKey\":\"F8BBA842ECF85\",\"SecretKey\":\"K951B6PE1waDMi640xX08PD3vg6EkVlz\",\"PaymentFee\":0.0}");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.UpdateData(
            table: "t_vibecommerce_payments_payment_providers",
            keyColumn: "Id",
            keyValue: "MomoPayment",
            column: "AdditionalSettings",
            value: "{\"IsSandbox\":true,\"PartnerCode\":\"MOMOIQA420180417\",\"AccessKey\":\"SvDmj2cOTYZmQQ3H\",\"SecretKey\":\"PPuDXq1KowPT1ftR8DvlQTHhC03aul17\",\"PaymentFee\":0.0}");
    }
}
