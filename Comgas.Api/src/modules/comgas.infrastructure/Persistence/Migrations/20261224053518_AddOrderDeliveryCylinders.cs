using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Comgas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderDeliveryCylinders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OrderDeliveryCylinders",
                columns: table => new
                {
                    ID_Order_Delivery_Cylinder = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_Order = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_Cylinder = table.Column<Guid>(type: "binary(16)", nullable: false),
                    Serial_Number = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ID_Delivery_Cylinder_Direction = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Gross_Weight_Kilograms = table.Column<decimal>(type: "decimal(8,3)", precision: 8, scale: 3, nullable: true),
                    Net_Weight_Kilograms = table.Column<decimal>(type: "decimal(8,3)", precision: 8, scale: 3, nullable: true),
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
                    table.PrimaryKey("PK_OrderDeliveryCylinders", x => x.ID_Order_Delivery_Cylinder);
                    table.ForeignKey(
                        name: "FK_OrderDeliveryCylinders_Cylinders",
                        column: x => x.ID_Cylinder,
                        principalTable: "Cylinders",
                        principalColumn: "ID_Cylinder");
                    table.ForeignKey(
                        name: "FK_OrderDeliveryCylinders_DeliveryCylinderDirections",
                        column: x => x.ID_Delivery_Cylinder_Direction,
                        principalTable: "DeliveryCylinderDirections",
                        principalColumn: "ID_Delivery_Cylinder_Direction");
                    table.ForeignKey(
                        name: "FK_OrderDeliveryCylinders_Orders",
                        column: x => x.ID_Order,
                        principalTable: "Orders",
                        principalColumn: "ID_Order");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IDX_OrderDeliveryCylinders_ID_Cylinder",
                table: "OrderDeliveryCylinders",
                column: "ID_Cylinder");

            migrationBuilder.CreateIndex(
                name: "IDX_OrderDeliveryCylinders_ID_Delivery_Cylinder_Direction",
                table: "OrderDeliveryCylinders",
                column: "ID_Delivery_Cylinder_Direction");

            migrationBuilder.CreateIndex(
                name: "IDX_OrderDeliveryCylinders_ID_Order",
                table: "OrderDeliveryCylinders",
                column: "ID_Order");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrderDeliveryCylinders");
        }
    }
}
