using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Comgas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRefunds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ID_Refunded_Payment",
                table: "Payments",
                type: "binary(16)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Refunded_Amount",
                table: "Payments",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateIndex(
                name: "IDX_Payments_ID_Refunded_Payment",
                table: "Payments",
                column: "ID_Refunded_Payment");

            migrationBuilder.AddForeignKey(
                name: "FK_Payments_Payments",
                table: "Payments",
                column: "ID_Refunded_Payment",
                principalTable: "Payments",
                principalColumn: "ID_Payment");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Payments_Payments",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IDX_Payments_ID_Refunded_Payment",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "ID_Refunded_Payment",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "Refunded_Amount",
                table: "Payments");
        }
    }
}
