using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Comgas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Orders",
                columns: table => new
                {
                    ID_Order = table.Column<Guid>(type: "binary(16)", nullable: false),
                    Reservation_Code = table.Column<string>(type: "char(10)", fixedLength: true, maxLength: 10, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ID_Contract = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_Pickup_Point = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_User_Customer = table.Column<Guid>(type: "binary(16)", nullable: true),
                    Access_Token_Hash = table.Column<string>(type: "char(64)", fixedLength: true, maxLength: 64, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ID_Order_Status = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Expected_Returned_Cylinders_Quantity = table.Column<int>(type: "int", nullable: false),
                    Language_Code = table.Column<string>(type: "char(2)", fixedLength: true, maxLength: 2, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Terms_Version = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Idempotency_Key = table.Column<Guid>(type: "binary(16)", nullable: false),
                    Paid_At = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Pickup_Available_From = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Pickup_Follow_Up_At = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Not_Collected_At = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Delivered_At = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Cancelled_At = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Row_Version = table.Column<int>(type: "int", nullable: false),
                    Holder_Email = table.Column<string>(type: "varchar(254)", maxLength: 254, nullable: false),
                    Holder_Full_Name = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false),
                    ID_Municipality_Holder = table.Column<Guid>(type: "binary(16)", nullable: false),
                    Holder_National_ID = table.Column<string>(type: "char(11)", fixedLength: true, maxLength: 11, nullable: false),
                    Holder_Phone = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    ID_Country_Payer = table.Column<string>(type: "char(2)", fixedLength: true, maxLength: 2, nullable: false),
                    Payer_Email = table.Column<string>(type: "varchar(254)", maxLength: 254, nullable: false),
                    Payer_Full_Name = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false),
                    Payer_Phone = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: true),
                    Subtotal_Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ID_Currency_Subtotal = table.Column<string>(type: "char(3)", fixedLength: true, maxLength: 3, nullable: false),
                    Total_Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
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
                    table.PrimaryKey("PK_Orders", x => x.ID_Order);
                    table.ForeignKey(
                        name: "FK_Orders_Contracts",
                        column: x => x.ID_Contract,
                        principalTable: "Contracts",
                        principalColumn: "ID_Contract");
                    table.ForeignKey(
                        name: "FK_Orders_OrderStatuses",
                        column: x => x.ID_Order_Status,
                        principalTable: "OrderStatuses",
                        principalColumn: "ID_Order_Status");
                    table.ForeignKey(
                        name: "FK_Orders_PickupPoints",
                        column: x => x.ID_Pickup_Point,
                        principalTable: "PickupPoints",
                        principalColumn: "ID_Pickup_Point");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Cylinders",
                columns: table => new
                {
                    ID_Cylinder = table.Column<Guid>(type: "binary(16)", nullable: false),
                    Serial_Number = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Weight_Kilograms = table.Column<decimal>(type: "decimal(8,3)", precision: 8, scale: 3, nullable: false),
                    Tare_Weight_Kilograms = table.Column<decimal>(type: "decimal(8,3)", precision: 8, scale: 3, nullable: false),
                    ID_Contract = table.Column<Guid>(type: "binary(16)", nullable: true),
                    ID_Order_Last = table.Column<Guid>(type: "binary(16)", nullable: true),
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
                    table.PrimaryKey("PK_Cylinders", x => x.ID_Cylinder);
                    table.ForeignKey(
                        name: "FK_Cylinders_Contracts",
                        column: x => x.ID_Contract,
                        principalTable: "Contracts",
                        principalColumn: "ID_Contract");
                    table.ForeignKey(
                        name: "FK_Cylinders_Orders",
                        column: x => x.ID_Order_Last,
                        principalTable: "Orders",
                        principalColumn: "ID_Order");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "OrderEvents",
                columns: table => new
                {
                    ID_Order_Event = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_Order = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_Order_Event_Type = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    ID_Order_Status_From = table.Column<byte>(type: "tinyint unsigned", nullable: true),
                    ID_Order_Status_To = table.Column<byte>(type: "tinyint unsigned", nullable: true),
                    Note = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Event_Data = table.Column<string>(type: "json", maxLength: 255, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Is_Visible_To_Payer = table.Column<bool>(type: "tinyint(1)", nullable: false),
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
                    table.PrimaryKey("PK_OrderEvents", x => x.ID_Order_Event);
                    table.ForeignKey(
                        name: "FK_OrderEvents_OrderEventTypes",
                        column: x => x.ID_Order_Event_Type,
                        principalTable: "OrderEventTypes",
                        principalColumn: "ID_Order_Event_Type");
                    table.ForeignKey(
                        name: "FK_OrderEvents_OrderStatuses",
                        column: x => x.ID_Order_Status_From,
                        principalTable: "OrderStatuses",
                        principalColumn: "ID_Order_Status");
                    table.ForeignKey(
                        name: "FK_OrderEvents_OrderStatuses_ID_Order_Status_To",
                        column: x => x.ID_Order_Status_To,
                        principalTable: "OrderStatuses",
                        principalColumn: "ID_Order_Status");
                    table.ForeignKey(
                        name: "FK_OrderEvents_Orders",
                        column: x => x.ID_Order,
                        principalTable: "Orders",
                        principalColumn: "ID_Order");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "OrderLines",
                columns: table => new
                {
                    ID_Order_Line = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_Order = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_Product = table.Column<Guid>(type: "binary(16)", nullable: false),
                    Product_Name = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Product_Slug = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ID_Product_Type = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Unit_Price_Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Items_Quantity = table.Column<int>(type: "int", nullable: false),
                    Line_Total_Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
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
                    table.PrimaryKey("PK_OrderLines", x => x.ID_Order_Line);
                    table.ForeignKey(
                        name: "FK_OrderLines_Orders",
                        column: x => x.ID_Order,
                        principalTable: "Orders",
                        principalColumn: "ID_Order");
                    table.ForeignKey(
                        name: "FK_OrderLines_ProductTypes",
                        column: x => x.ID_Product_Type,
                        principalTable: "ProductTypes",
                        principalColumn: "ID_Product_Type");
                    table.ForeignKey(
                        name: "FK_OrderLines_Products",
                        column: x => x.ID_Product,
                        principalTable: "Products",
                        principalColumn: "ID_Product");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IDX_Cylinders_ID_Contract",
                table: "Cylinders",
                column: "ID_Contract");

            migrationBuilder.CreateIndex(
                name: "IDX_Cylinders_ID_Order_Last",
                table: "Cylinders",
                column: "ID_Order_Last");

            migrationBuilder.CreateIndex(
                name: "UK_Cylinders_Serial_Number_Active_Unique_Marker",
                table: "Cylinders",
                columns: new[] { "Serial_Number", "Active_Unique_Marker" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IDX_OrderEvents_ID_Order_Created_At",
                table: "OrderEvents",
                columns: new[] { "ID_Order", "Created_At" });

            migrationBuilder.CreateIndex(
                name: "IDX_OrderEvents_ID_Order_Event_Type",
                table: "OrderEvents",
                column: "ID_Order_Event_Type");

            migrationBuilder.CreateIndex(
                name: "IDX_OrderEvents_ID_Order_Status_From",
                table: "OrderEvents",
                column: "ID_Order_Status_From");

            migrationBuilder.CreateIndex(
                name: "IDX_OrderEvents_ID_Order_Status_To",
                table: "OrderEvents",
                column: "ID_Order_Status_To");

            migrationBuilder.CreateIndex(
                name: "IDX_OrderLines_ID_Order",
                table: "OrderLines",
                column: "ID_Order");

            migrationBuilder.CreateIndex(
                name: "IDX_OrderLines_ID_Product",
                table: "OrderLines",
                column: "ID_Product");

            migrationBuilder.CreateIndex(
                name: "IDX_OrderLines_ID_Product_Type",
                table: "OrderLines",
                column: "ID_Product_Type");

            migrationBuilder.CreateIndex(
                name: "IDX_Orders_ID_Contract_Created_At",
                table: "Orders",
                columns: new[] { "ID_Contract", "Created_At" });

            migrationBuilder.CreateIndex(
                name: "IDX_Orders_ID_Order_Status_Pickup_Available_From",
                table: "Orders",
                columns: new[] { "ID_Order_Status", "Pickup_Available_From" });

            migrationBuilder.CreateIndex(
                name: "IDX_Orders_ID_Pickup_Point_ID_Order_Status",
                table: "Orders",
                columns: new[] { "ID_Pickup_Point", "ID_Order_Status" });

            migrationBuilder.CreateIndex(
                name: "IDX_Orders_ID_User_Customer_Created_At",
                table: "Orders",
                columns: new[] { "ID_User_Customer", "Created_At" });

            migrationBuilder.CreateIndex(
                name: "IDX_Orders_Not_Collected_At",
                table: "Orders",
                column: "Not_Collected_At");

            migrationBuilder.CreateIndex(
                name: "UK_Orders_Idempotency_Key",
                table: "Orders",
                column: "Idempotency_Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UK_Orders_Reservation_Code",
                table: "Orders",
                column: "Reservation_Code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Cylinders");

            migrationBuilder.DropTable(
                name: "OrderEvents");

            migrationBuilder.DropTable(
                name: "OrderLines");

            migrationBuilder.DropTable(
                name: "Orders");
        }
    }
}
