using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Comgas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Products",
                columns: table => new
                {
                    ID_Product = table.Column<Guid>(type: "binary(16)", nullable: false),
                    Slug = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Product_Name = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ID_Product_Type = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Weight_Kilograms = table.Column<decimal>(type: "decimal(8,3)", precision: 8, scale: 3, nullable: true),
                    Sort_Order = table.Column<int>(type: "int", nullable: false),
                    Is_Active = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Active_Unique_Marker = table.Column<sbyte>(type: "tinyint", nullable: true, computedColumnSql: "IF(`Deleted` = 0, 1, NULL)", stored: true),
                    Price_Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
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
                    table.PrimaryKey("PK_Products", x => x.ID_Product);
                    table.ForeignKey(
                        name: "FK_Products_ProductTypes",
                        column: x => x.ID_Product_Type,
                        principalTable: "ProductTypes",
                        principalColumn: "ID_Product_Type");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Provinces",
                columns: table => new
                {
                    ID_Province = table.Column<Guid>(type: "binary(16)", nullable: false),
                    Province_Name = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Is_Active = table.Column<bool>(type: "tinyint(1)", nullable: false),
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
                    table.PrimaryKey("PK_Provinces", x => x.ID_Province);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Municipalities",
                columns: table => new
                {
                    ID_Municipality = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_Province = table.Column<Guid>(type: "binary(16)", nullable: false),
                    Municipality_Name = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Is_Active = table.Column<bool>(type: "tinyint(1)", nullable: false),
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
                    table.PrimaryKey("PK_Municipalities", x => x.ID_Municipality);
                    table.ForeignKey(
                        name: "FK_Municipalities_Provinces",
                        column: x => x.ID_Province,
                        principalTable: "Provinces",
                        principalColumn: "ID_Province");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "PickupPoints",
                columns: table => new
                {
                    ID_Pickup_Point = table.Column<Guid>(type: "binary(16)", nullable: false),
                    Pickup_Point_Code = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Pickup_Point_Name = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ID_Municipality = table.Column<Guid>(type: "binary(16)", nullable: false),
                    Address = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Directions = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Phone = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Latitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    Longitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    Sort_Order = table.Column<int>(type: "int", nullable: false),
                    Is_Active = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Is_Provisional = table.Column<bool>(type: "tinyint(1)", nullable: false),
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
                    table.PrimaryKey("PK_PickupPoints", x => x.ID_Pickup_Point);
                    table.ForeignKey(
                        name: "FK_PickupPoints_Municipalities",
                        column: x => x.ID_Municipality,
                        principalTable: "Municipalities",
                        principalColumn: "ID_Municipality");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "PickupPointOpeningHours",
                columns: table => new
                {
                    ID_Pickup_Point_Opening_Hour = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_Pickup_Point = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_Week_Day = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Opens_At = table.Column<TimeOnly>(type: "time", nullable: false),
                    Closes_At = table.Column<TimeOnly>(type: "time", nullable: false),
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
                    table.PrimaryKey("PK_PickupPointOpeningHours", x => x.ID_Pickup_Point_Opening_Hour);
                    table.ForeignKey(
                        name: "FK_PickupPointOpeningHours_PickupPoints",
                        column: x => x.ID_Pickup_Point,
                        principalTable: "PickupPoints",
                        principalColumn: "ID_Pickup_Point");
                    table.ForeignKey(
                        name: "FK_PickupPointOpeningHours_WeekDays",
                        column: x => x.ID_Week_Day,
                        principalTable: "WeekDays",
                        principalColumn: "ID_Week_Day");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "PickupPointProducts",
                columns: table => new
                {
                    ID_Pickup_Point_Product = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_Pickup_Point = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_Product = table.Column<Guid>(type: "binary(16)", nullable: false),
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
                    table.PrimaryKey("PK_PickupPointProducts", x => x.ID_Pickup_Point_Product);
                    table.ForeignKey(
                        name: "FK_PickupPointProducts_PickupPoints",
                        column: x => x.ID_Pickup_Point,
                        principalTable: "PickupPoints",
                        principalColumn: "ID_Pickup_Point");
                    table.ForeignKey(
                        name: "FK_PickupPointProducts_Products",
                        column: x => x.ID_Product,
                        principalTable: "Products",
                        principalColumn: "ID_Product");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.InsertData(
                table: "Provinces",
                columns: new[] { "ID_Province", "Created_At", "Created_By", "Deleted", "Deleted_At", "Deleted_By", "Is_Active", "Province_Name", "Updated_At", "Updated_By" },
                values: new object[,]
                {
                    { new Guid("0193e2c0-0000-7000-8000-000000000001"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, true, "Pinar del Río", null, null },
                    { new Guid("0193e2c0-0000-7000-8000-000000000002"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, true, "Artemisa", null, null },
                    { new Guid("0193e2c0-0000-7000-8000-000000000003"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, true, "La Habana", null, null },
                    { new Guid("0193e2c0-0000-7000-8000-000000000004"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, true, "Mayabeque", null, null },
                    { new Guid("0193e2c0-0000-7000-8000-000000000005"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, true, "Matanzas", null, null },
                    { new Guid("0193e2c0-0000-7000-8000-000000000006"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, true, "Cienfuegos", null, null },
                    { new Guid("0193e2c0-0000-7000-8000-000000000007"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, true, "Villa Clara", null, null },
                    { new Guid("0193e2c0-0000-7000-8000-000000000008"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, true, "Sancti Spíritus", null, null },
                    { new Guid("0193e2c0-0000-7000-8000-000000000009"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, true, "Ciego de Ávila", null, null },
                    { new Guid("0193e2c0-0000-7000-8000-000000000010"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, true, "Camagüey", null, null },
                    { new Guid("0193e2c0-0000-7000-8000-000000000011"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, true, "Las Tunas", null, null },
                    { new Guid("0193e2c0-0000-7000-8000-000000000012"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, true, "Holguín", null, null },
                    { new Guid("0193e2c0-0000-7000-8000-000000000013"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, true, "Granma", null, null },
                    { new Guid("0193e2c0-0000-7000-8000-000000000014"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, true, "Santiago de Cuba", null, null },
                    { new Guid("0193e2c0-0000-7000-8000-000000000015"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, true, "Guantánamo", null, null },
                    { new Guid("0193e2c0-0000-7000-8000-000000000016"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, true, "Isla de la Juventud", null, null }
                });

            migrationBuilder.InsertData(
                table: "Municipalities",
                columns: new[] { "ID_Municipality", "Created_At", "Created_By", "Deleted", "Deleted_At", "Deleted_By", "Is_Active", "Municipality_Name", "ID_Province", "Updated_At", "Updated_By" },
                values: new object[,]
                {
                    { new Guid("0193e2c0-0001-7000-8000-000100000001"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Consolación del Sur", new Guid("0193e2c0-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000100000002"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Guane", new Guid("0193e2c0-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000100000003"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "La Palma", new Guid("0193e2c0-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000100000004"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Los Palacios", new Guid("0193e2c0-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000100000005"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Mantua", new Guid("0193e2c0-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000100000006"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Minas de Matahambre", new Guid("0193e2c0-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000100000007"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Pinar del Río", new Guid("0193e2c0-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000100000008"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "San Juan y Martínez", new Guid("0193e2c0-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000100000009"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "San Luis", new Guid("0193e2c0-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000100000010"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Sandino", new Guid("0193e2c0-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000100000011"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Viñales", new Guid("0193e2c0-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000200000001"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Alquízar", new Guid("0193e2c0-0000-7000-8000-000000000002"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000200000002"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Artemisa", new Guid("0193e2c0-0000-7000-8000-000000000002"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000200000003"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Bahía Honda", new Guid("0193e2c0-0000-7000-8000-000000000002"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000200000004"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Bauta", new Guid("0193e2c0-0000-7000-8000-000000000002"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000200000005"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Caimito", new Guid("0193e2c0-0000-7000-8000-000000000002"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000200000006"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Candelaria", new Guid("0193e2c0-0000-7000-8000-000000000002"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000200000007"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Guanajay", new Guid("0193e2c0-0000-7000-8000-000000000002"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000200000008"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Güira de Melena", new Guid("0193e2c0-0000-7000-8000-000000000002"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000200000009"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Mariel", new Guid("0193e2c0-0000-7000-8000-000000000002"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000200000010"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "San Antonio de los Baños", new Guid("0193e2c0-0000-7000-8000-000000000002"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000200000011"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "San Cristóbal", new Guid("0193e2c0-0000-7000-8000-000000000002"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000300000001"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Arroyo Naranjo", new Guid("0193e2c0-0000-7000-8000-000000000003"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000300000002"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Boyeros", new Guid("0193e2c0-0000-7000-8000-000000000003"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000300000003"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Centro Habana", new Guid("0193e2c0-0000-7000-8000-000000000003"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000300000004"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Cerro", new Guid("0193e2c0-0000-7000-8000-000000000003"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000300000005"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Cotorro", new Guid("0193e2c0-0000-7000-8000-000000000003"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000300000006"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Diez de Octubre", new Guid("0193e2c0-0000-7000-8000-000000000003"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000300000007"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Guanabacoa", new Guid("0193e2c0-0000-7000-8000-000000000003"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000300000008"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "La Habana del Este", new Guid("0193e2c0-0000-7000-8000-000000000003"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000300000009"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "La Habana Vieja", new Guid("0193e2c0-0000-7000-8000-000000000003"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000300000010"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "La Lisa", new Guid("0193e2c0-0000-7000-8000-000000000003"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000300000011"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Marianao", new Guid("0193e2c0-0000-7000-8000-000000000003"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000300000012"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Playa", new Guid("0193e2c0-0000-7000-8000-000000000003"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000300000013"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Plaza de la Revolución", new Guid("0193e2c0-0000-7000-8000-000000000003"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000300000014"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Regla", new Guid("0193e2c0-0000-7000-8000-000000000003"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000300000015"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "San Miguel del Padrón", new Guid("0193e2c0-0000-7000-8000-000000000003"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000400000001"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Batabanó", new Guid("0193e2c0-0000-7000-8000-000000000004"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000400000002"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Bejucal", new Guid("0193e2c0-0000-7000-8000-000000000004"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000400000003"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Güines", new Guid("0193e2c0-0000-7000-8000-000000000004"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000400000004"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Jaruco", new Guid("0193e2c0-0000-7000-8000-000000000004"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000400000005"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Madruga", new Guid("0193e2c0-0000-7000-8000-000000000004"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000400000006"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Melena del Sur", new Guid("0193e2c0-0000-7000-8000-000000000004"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000400000007"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Nueva Paz", new Guid("0193e2c0-0000-7000-8000-000000000004"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000400000008"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Quivicán", new Guid("0193e2c0-0000-7000-8000-000000000004"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000400000009"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "San José de las Lajas", new Guid("0193e2c0-0000-7000-8000-000000000004"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000400000010"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "San Nicolás", new Guid("0193e2c0-0000-7000-8000-000000000004"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000400000011"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Santa Cruz del Norte", new Guid("0193e2c0-0000-7000-8000-000000000004"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000500000001"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Calimete", new Guid("0193e2c0-0000-7000-8000-000000000005"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000500000002"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Cárdenas", new Guid("0193e2c0-0000-7000-8000-000000000005"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000500000003"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Ciénaga de Zapata", new Guid("0193e2c0-0000-7000-8000-000000000005"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000500000004"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Colón", new Guid("0193e2c0-0000-7000-8000-000000000005"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000500000005"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Jagüey Grande", new Guid("0193e2c0-0000-7000-8000-000000000005"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000500000006"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Jovellanos", new Guid("0193e2c0-0000-7000-8000-000000000005"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000500000007"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Limonar", new Guid("0193e2c0-0000-7000-8000-000000000005"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000500000008"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Los Arabos", new Guid("0193e2c0-0000-7000-8000-000000000005"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000500000009"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Martí", new Guid("0193e2c0-0000-7000-8000-000000000005"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000500000010"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Matanzas", new Guid("0193e2c0-0000-7000-8000-000000000005"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000500000011"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Pedro Betancourt", new Guid("0193e2c0-0000-7000-8000-000000000005"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000500000012"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Perico", new Guid("0193e2c0-0000-7000-8000-000000000005"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000500000013"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Unión de Reyes", new Guid("0193e2c0-0000-7000-8000-000000000005"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000600000001"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Abreus", new Guid("0193e2c0-0000-7000-8000-000000000006"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000600000002"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Aguada de Pasajeros", new Guid("0193e2c0-0000-7000-8000-000000000006"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000600000003"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Cienfuegos", new Guid("0193e2c0-0000-7000-8000-000000000006"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000600000004"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Cruces", new Guid("0193e2c0-0000-7000-8000-000000000006"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000600000005"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Cumanayagua", new Guid("0193e2c0-0000-7000-8000-000000000006"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000600000006"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Lajas", new Guid("0193e2c0-0000-7000-8000-000000000006"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000600000007"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Palmira", new Guid("0193e2c0-0000-7000-8000-000000000006"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000600000008"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Rodas", new Guid("0193e2c0-0000-7000-8000-000000000006"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000700000001"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Caibarién", new Guid("0193e2c0-0000-7000-8000-000000000007"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000700000002"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Camajuaní", new Guid("0193e2c0-0000-7000-8000-000000000007"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000700000003"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Cifuentes", new Guid("0193e2c0-0000-7000-8000-000000000007"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000700000004"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Corralillo", new Guid("0193e2c0-0000-7000-8000-000000000007"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000700000005"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Encrucijada", new Guid("0193e2c0-0000-7000-8000-000000000007"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000700000006"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Manicaragua", new Guid("0193e2c0-0000-7000-8000-000000000007"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000700000007"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Placetas", new Guid("0193e2c0-0000-7000-8000-000000000007"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000700000008"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Quemado de Güines", new Guid("0193e2c0-0000-7000-8000-000000000007"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000700000009"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Ranchuelo", new Guid("0193e2c0-0000-7000-8000-000000000007"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000700000010"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Remedios", new Guid("0193e2c0-0000-7000-8000-000000000007"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000700000011"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Sagua la Grande", new Guid("0193e2c0-0000-7000-8000-000000000007"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000700000012"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Santa Clara", new Guid("0193e2c0-0000-7000-8000-000000000007"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000700000013"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Santo Domingo", new Guid("0193e2c0-0000-7000-8000-000000000007"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000800000001"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Cabaiguán", new Guid("0193e2c0-0000-7000-8000-000000000008"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000800000002"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Fomento", new Guid("0193e2c0-0000-7000-8000-000000000008"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000800000003"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Jatibonico", new Guid("0193e2c0-0000-7000-8000-000000000008"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000800000004"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "La Sierpe", new Guid("0193e2c0-0000-7000-8000-000000000008"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000800000005"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Sancti Spíritus", new Guid("0193e2c0-0000-7000-8000-000000000008"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000800000006"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Taguasco", new Guid("0193e2c0-0000-7000-8000-000000000008"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000800000007"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Trinidad", new Guid("0193e2c0-0000-7000-8000-000000000008"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000800000008"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Yaguajay", new Guid("0193e2c0-0000-7000-8000-000000000008"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000900000001"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Baraguá", new Guid("0193e2c0-0000-7000-8000-000000000009"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000900000002"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Bolivia", new Guid("0193e2c0-0000-7000-8000-000000000009"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000900000003"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Chambas", new Guid("0193e2c0-0000-7000-8000-000000000009"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000900000004"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Ciego de Ávila", new Guid("0193e2c0-0000-7000-8000-000000000009"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000900000005"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Ciro Redondo", new Guid("0193e2c0-0000-7000-8000-000000000009"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000900000006"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Florencia", new Guid("0193e2c0-0000-7000-8000-000000000009"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000900000007"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Majagua", new Guid("0193e2c0-0000-7000-8000-000000000009"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000900000008"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Morón", new Guid("0193e2c0-0000-7000-8000-000000000009"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000900000009"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Primero de Enero", new Guid("0193e2c0-0000-7000-8000-000000000009"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-000900000010"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Venezuela", new Guid("0193e2c0-0000-7000-8000-000000000009"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001000000001"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Camagüey", new Guid("0193e2c0-0000-7000-8000-000000000010"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001000000002"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Carlos Manuel de Céspedes", new Guid("0193e2c0-0000-7000-8000-000000000010"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001000000003"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Esmeralda", new Guid("0193e2c0-0000-7000-8000-000000000010"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001000000004"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Florida", new Guid("0193e2c0-0000-7000-8000-000000000010"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001000000005"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Guáimaro", new Guid("0193e2c0-0000-7000-8000-000000000010"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001000000006"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Jimaguayú", new Guid("0193e2c0-0000-7000-8000-000000000010"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001000000007"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Minas", new Guid("0193e2c0-0000-7000-8000-000000000010"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001000000008"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Najasa", new Guid("0193e2c0-0000-7000-8000-000000000010"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001000000009"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Nuevitas", new Guid("0193e2c0-0000-7000-8000-000000000010"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001000000010"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Santa Cruz del Sur", new Guid("0193e2c0-0000-7000-8000-000000000010"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001000000011"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Sibanicú", new Guid("0193e2c0-0000-7000-8000-000000000010"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001000000012"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Sierra de Cubitas", new Guid("0193e2c0-0000-7000-8000-000000000010"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001000000013"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Vertientes", new Guid("0193e2c0-0000-7000-8000-000000000010"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001100000001"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Amancio", new Guid("0193e2c0-0000-7000-8000-000000000011"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001100000002"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Colombia", new Guid("0193e2c0-0000-7000-8000-000000000011"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001100000003"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Jesús Menéndez", new Guid("0193e2c0-0000-7000-8000-000000000011"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001100000004"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Jobabo", new Guid("0193e2c0-0000-7000-8000-000000000011"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001100000005"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Las Tunas", new Guid("0193e2c0-0000-7000-8000-000000000011"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001100000006"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Majibacoa", new Guid("0193e2c0-0000-7000-8000-000000000011"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001100000007"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Manatí", new Guid("0193e2c0-0000-7000-8000-000000000011"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001100000008"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Puerto Padre", new Guid("0193e2c0-0000-7000-8000-000000000011"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001200000001"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Antilla", new Guid("0193e2c0-0000-7000-8000-000000000012"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001200000002"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Báguanos", new Guid("0193e2c0-0000-7000-8000-000000000012"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001200000003"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Banes", new Guid("0193e2c0-0000-7000-8000-000000000012"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001200000004"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Cacocum", new Guid("0193e2c0-0000-7000-8000-000000000012"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001200000005"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Calixto García", new Guid("0193e2c0-0000-7000-8000-000000000012"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001200000006"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Cueto", new Guid("0193e2c0-0000-7000-8000-000000000012"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001200000007"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Frank País", new Guid("0193e2c0-0000-7000-8000-000000000012"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001200000008"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Gibara", new Guid("0193e2c0-0000-7000-8000-000000000012"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001200000009"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Holguín", new Guid("0193e2c0-0000-7000-8000-000000000012"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001200000010"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Mayarí", new Guid("0193e2c0-0000-7000-8000-000000000012"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001200000011"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Moa", new Guid("0193e2c0-0000-7000-8000-000000000012"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001200000012"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Rafael Freyre", new Guid("0193e2c0-0000-7000-8000-000000000012"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001200000013"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Sagua de Tánamo", new Guid("0193e2c0-0000-7000-8000-000000000012"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001200000014"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Urbano Noris", new Guid("0193e2c0-0000-7000-8000-000000000012"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001300000001"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Bartolomé Masó", new Guid("0193e2c0-0000-7000-8000-000000000013"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001300000002"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Bayamo", new Guid("0193e2c0-0000-7000-8000-000000000013"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001300000003"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Buey Arriba", new Guid("0193e2c0-0000-7000-8000-000000000013"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001300000004"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Campechuela", new Guid("0193e2c0-0000-7000-8000-000000000013"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001300000005"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Cauto Cristo", new Guid("0193e2c0-0000-7000-8000-000000000013"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001300000006"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Guisa", new Guid("0193e2c0-0000-7000-8000-000000000013"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001300000007"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Jiguaní", new Guid("0193e2c0-0000-7000-8000-000000000013"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001300000008"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Manzanillo", new Guid("0193e2c0-0000-7000-8000-000000000013"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001300000009"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Media Luna", new Guid("0193e2c0-0000-7000-8000-000000000013"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001300000010"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Niquero", new Guid("0193e2c0-0000-7000-8000-000000000013"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001300000011"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Pilón", new Guid("0193e2c0-0000-7000-8000-000000000013"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001300000012"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Río Cauto", new Guid("0193e2c0-0000-7000-8000-000000000013"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001300000013"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Yara", new Guid("0193e2c0-0000-7000-8000-000000000013"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001400000001"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Contramaestre", new Guid("0193e2c0-0000-7000-8000-000000000014"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001400000002"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Guamá", new Guid("0193e2c0-0000-7000-8000-000000000014"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001400000003"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Mella", new Guid("0193e2c0-0000-7000-8000-000000000014"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001400000004"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Palma Soriano", new Guid("0193e2c0-0000-7000-8000-000000000014"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001400000005"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "San Luis", new Guid("0193e2c0-0000-7000-8000-000000000014"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001400000006"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Santiago de Cuba", new Guid("0193e2c0-0000-7000-8000-000000000014"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001400000007"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Segundo Frente", new Guid("0193e2c0-0000-7000-8000-000000000014"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001400000008"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Songo-La Maya", new Guid("0193e2c0-0000-7000-8000-000000000014"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001400000009"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Tercer Frente", new Guid("0193e2c0-0000-7000-8000-000000000014"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001500000001"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Baracoa", new Guid("0193e2c0-0000-7000-8000-000000000015"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001500000002"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Caimanera", new Guid("0193e2c0-0000-7000-8000-000000000015"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001500000003"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "El Salvador", new Guid("0193e2c0-0000-7000-8000-000000000015"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001500000004"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Guantánamo", new Guid("0193e2c0-0000-7000-8000-000000000015"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001500000005"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Imías", new Guid("0193e2c0-0000-7000-8000-000000000015"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001500000006"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Maisí", new Guid("0193e2c0-0000-7000-8000-000000000015"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001500000007"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Manuel Tames", new Guid("0193e2c0-0000-7000-8000-000000000015"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001500000008"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Niceto Pérez", new Guid("0193e2c0-0000-7000-8000-000000000015"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001500000009"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "San Antonio del Sur", new Guid("0193e2c0-0000-7000-8000-000000000015"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001500000010"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Yateras", new Guid("0193e2c0-0000-7000-8000-000000000015"), null, null },
                    { new Guid("0193e2c0-0001-7000-8000-001600000001"), new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), null, false, null, null, false, "Isla de la Juventud", new Guid("0193e2c0-0000-7000-8000-000000000016"), null, null }
                });

            migrationBuilder.CreateIndex(
                name: "UK_Municipalities_ID_Province_Municipality_Name",
                table: "Municipalities",
                columns: new[] { "ID_Province", "Municipality_Name", "Active_Unique_Marker" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IDX_PickupPointOpeningHours_ID_Week_Day",
                table: "PickupPointOpeningHours",
                column: "ID_Week_Day");

            migrationBuilder.CreateIndex(
                name: "UK_PickupPointOpeningHours_ID_Pickup_Point_ID_Week_Day",
                table: "PickupPointOpeningHours",
                columns: new[] { "ID_Pickup_Point", "ID_Week_Day", "Active_Unique_Marker" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IDX_PickupPointProducts_ID_Product",
                table: "PickupPointProducts",
                column: "ID_Product");

            migrationBuilder.CreateIndex(
                name: "UK_PickupPointProducts_ID_Pickup_Point_ID_Product",
                table: "PickupPointProducts",
                columns: new[] { "ID_Pickup_Point", "ID_Product", "Active_Unique_Marker" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IDX_PickupPoints_ID_Municipality_Is_Active",
                table: "PickupPoints",
                columns: new[] { "ID_Municipality", "Is_Active" });

            migrationBuilder.CreateIndex(
                name: "UK_PickupPoints_Pickup_Point_Code_Active_Unique_Marker",
                table: "PickupPoints",
                columns: new[] { "Pickup_Point_Code", "Active_Unique_Marker" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IDX_Products_ID_Product_Type",
                table: "Products",
                column: "ID_Product_Type");

            migrationBuilder.CreateIndex(
                name: "UK_Products_Slug_Active_Unique_Marker",
                table: "Products",
                columns: new[] { "Slug", "Active_Unique_Marker" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UK_Provinces_Province_Name_Active_Unique_Marker",
                table: "Provinces",
                columns: new[] { "Province_Name", "Active_Unique_Marker" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PickupPointOpeningHours");

            migrationBuilder.DropTable(
                name: "PickupPointProducts");

            migrationBuilder.DropTable(
                name: "PickupPoints");

            migrationBuilder.DropTable(
                name: "Products");

            migrationBuilder.DropTable(
                name: "Municipalities");

            migrationBuilder.DropTable(
                name: "Provinces");
        }
    }
}
