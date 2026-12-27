using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Comgas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSalesQuotaBackOnSaleOn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "Back_On_Sale_On",
                table: "SalesQuotas",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "Back_On_Sale_On",
                table: "SalesQuotaChanges",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Back_On_Sale_On",
                table: "SalesQuotas");

            migrationBuilder.DropColumn(
                name: "Back_On_Sale_On",
                table: "SalesQuotaChanges");
        }
    }
}
