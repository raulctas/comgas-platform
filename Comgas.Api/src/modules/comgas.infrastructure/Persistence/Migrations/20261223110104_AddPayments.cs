using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Comgas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Payments",
                columns: table => new
                {
                    ID_Payment = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_Order = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_Payment_Kind = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    ID_Payment_Provider = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Provider_Reference = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ID_Payment_Status = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Provider_Notification = table.Column<string>(type: "json", maxLength: 255, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Completed_At = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Row_Version = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ID_Currency = table.Column<string>(type: "char(3)", fixedLength: true, maxLength: 3, nullable: false),
                    Created_At = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    Created_By = table.Column<Guid>(type: "binary(16)", nullable: true),
                    Updated_At = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Updated_By = table.Column<Guid>(type: "binary(16)", nullable: true),
                    Deleted = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Deleted_At = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Deleted_By = table.Column<Guid>(type: "binary(16)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Payments", x => x.ID_Payment);
                    table.ForeignKey(
                        name: "FK_Payments_Orders",
                        column: x => x.ID_Order,
                        principalTable: "Orders",
                        principalColumn: "ID_Order");
                    table.ForeignKey(
                        name: "FK_Payments_PaymentKinds",
                        column: x => x.ID_Payment_Kind,
                        principalTable: "PaymentKinds",
                        principalColumn: "ID_Payment_Kind");
                    table.ForeignKey(
                        name: "FK_Payments_PaymentProviders",
                        column: x => x.ID_Payment_Provider,
                        principalTable: "PaymentProviders",
                        principalColumn: "ID_Payment_Provider");
                    table.ForeignKey(
                        name: "FK_Payments_PaymentStatuses",
                        column: x => x.ID_Payment_Status,
                        principalTable: "PaymentStatuses",
                        principalColumn: "ID_Payment_Status");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IDX_Payments_ID_Order_ID_Payment_Status",
                table: "Payments",
                columns: new[] { "ID_Order", "ID_Payment_Status" });

            migrationBuilder.CreateIndex(
                name: "IDX_Payments_ID_Payment_Kind",
                table: "Payments",
                column: "ID_Payment_Kind");

            migrationBuilder.CreateIndex(
                name: "IDX_Payments_ID_Payment_Status",
                table: "Payments",
                column: "ID_Payment_Status");

            migrationBuilder.CreateIndex(
                name: "UK_Payments_ID_Payment_Provider_Provider_Reference",
                table: "Payments",
                columns: new[] { "ID_Payment_Provider", "Provider_Reference" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Payments");
        }
    }
}
