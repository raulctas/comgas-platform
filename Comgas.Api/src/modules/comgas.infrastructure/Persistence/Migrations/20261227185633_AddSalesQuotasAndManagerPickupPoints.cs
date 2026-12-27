using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Comgas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSalesQuotasAndManagerPickupPoints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Holds_Quota",
                table: "Orders",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "ManagerPickupPoints",
                columns: table => new
                {
                    ID_Manager_Pickup_Point = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_User = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_Pickup_Point = table.Column<Guid>(type: "binary(16)", nullable: false),
                    Active_Unique_Marker = table.Column<sbyte>(type: "tinyint", nullable: true, computedColumnSql: "IF(`Deleted` = 0, 1, NULL)", stored: true),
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
                    table.PrimaryKey("PK_ManagerPickupPoints", x => x.ID_Manager_Pickup_Point);
                    table.ForeignKey(
                        name: "FK_ManagerPickupPoints_PickupPoints",
                        column: x => x.ID_Pickup_Point,
                        principalTable: "PickupPoints",
                        principalColumn: "ID_Pickup_Point");
                    table.ForeignKey(
                        name: "FK_ManagerPickupPoints_Users",
                        column: x => x.ID_User,
                        principalTable: "Users",
                        principalColumn: "ID_User");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "SalesQuotas",
                columns: table => new
                {
                    ID_Sales_Quota = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_Pickup_Point = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_Product = table.Column<Guid>(type: "binary(16)", nullable: false),
                    Available_Quantity = table.Column<int>(type: "int", nullable: false),
                    Row_Version = table.Column<int>(type: "int", nullable: false),
                    Active_Unique_Marker = table.Column<sbyte>(type: "tinyint", nullable: true, computedColumnSql: "IF(`Deleted` = 0, 1, NULL)", stored: true),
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
                    table.PrimaryKey("PK_SalesQuotas", x => x.ID_Sales_Quota);
                    table.ForeignKey(
                        name: "FK_SalesQuotas_PickupPoints",
                        column: x => x.ID_Pickup_Point,
                        principalTable: "PickupPoints",
                        principalColumn: "ID_Pickup_Point");
                    table.ForeignKey(
                        name: "FK_SalesQuotas_Products",
                        column: x => x.ID_Product,
                        principalTable: "Products",
                        principalColumn: "ID_Product");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "SalesQuotaChanges",
                columns: table => new
                {
                    ID_Sales_Quota_Change = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_Sales_Quota = table.Column<Guid>(type: "binary(16)", nullable: false),
                    Quantity_From = table.Column<int>(type: "int", nullable: true),
                    Quantity_To = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_SalesQuotaChanges", x => x.ID_Sales_Quota_Change);
                    table.ForeignKey(
                        name: "FK_SalesQuotaChanges_SalesQuotas",
                        column: x => x.ID_Sales_Quota,
                        principalTable: "SalesQuotas",
                        principalColumn: "ID_Sales_Quota");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.InsertData(
                table: "AccountRoles",
                columns: new[] { "ID_Account_Role", "Account_Role_Code", "Account_Role_Description" },
                values: new object[] { (byte)4, "AdministrativeDirector", "Administrative director" });

            migrationBuilder.CreateIndex(
                name: "IDX_ManagerPickupPoints_ID_Pickup_Point",
                table: "ManagerPickupPoints",
                column: "ID_Pickup_Point");

            migrationBuilder.CreateIndex(
                name: "UK_ManagerPickupPoints_ID_User_ID_Pickup_Point",
                table: "ManagerPickupPoints",
                columns: new[] { "ID_User", "ID_Pickup_Point", "Active_Unique_Marker" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IDX_SalesQuotaChanges_Created_At",
                table: "SalesQuotaChanges",
                column: "Created_At");

            migrationBuilder.CreateIndex(
                name: "IDX_SalesQuotaChanges_ID_Sales_Quota",
                table: "SalesQuotaChanges",
                column: "ID_Sales_Quota");

            migrationBuilder.CreateIndex(
                name: "IDX_SalesQuotas_ID_Product",
                table: "SalesQuotas",
                column: "ID_Product");

            migrationBuilder.CreateIndex(
                name: "UK_SalesQuotas_ID_Pickup_Point_ID_Product",
                table: "SalesQuotas",
                columns: new[] { "ID_Pickup_Point", "ID_Product", "Active_Unique_Marker" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ManagerPickupPoints");

            migrationBuilder.DropTable(
                name: "SalesQuotaChanges");

            migrationBuilder.DropTable(
                name: "SalesQuotas");

            migrationBuilder.DeleteData(
                table: "AccountRoles",
                keyColumn: "ID_Account_Role",
                keyValue: (byte)4);

            migrationBuilder.DropColumn(
                name: "Holds_Quota",
                table: "Orders");
        }
    }
}
