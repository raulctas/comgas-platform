using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Comgas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddContracts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ContractNumberSequences",
                columns: table => new
                {
                    Sequence_Year = table.Column<int>(type: "int", nullable: false),
                    Last_Value = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContractNumberSequences", x => x.Sequence_Year);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Contracts",
                columns: table => new
                {
                    ID_Contract = table.Column<Guid>(type: "binary(16)", nullable: false),
                    Contract_Number = table.Column<string>(type: "char(16)", fixedLength: true, maxLength: 16, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ID_Customer_Segment = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    ID_Business_Type = table.Column<byte>(type: "tinyint unsigned", nullable: true),
                    Business_Name = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Tax_ID = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Holder_Full_Name = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    National_ID = table.Column<string>(type: "char(11)", fixedLength: true, maxLength: 11, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Phone = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Email = table.Column<string>(type: "varchar(254)", maxLength: 254, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Address = table.Column<string>(type: "varchar(250)", maxLength: 250, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ID_Municipality = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_Pickup_Point_Preferred = table.Column<Guid>(type: "binary(16)", nullable: true),
                    ID_Contract_Status = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Language_Code = table.Column<string>(type: "char(2)", fixedLength: true, maxLength: 2, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Terms_Accepted_At = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    Terms_Version = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Terms_Language_Code = table.Column<string>(type: "char(2)", fixedLength: true, maxLength: 2, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Idempotency_Key = table.Column<Guid>(type: "binary(16)", nullable: false),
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
                    table.PrimaryKey("PK_Contracts", x => x.ID_Contract);
                    table.ForeignKey(
                        name: "FK_Contracts_BusinessTypes",
                        column: x => x.ID_Business_Type,
                        principalTable: "BusinessTypes",
                        principalColumn: "ID_Business_Type");
                    table.ForeignKey(
                        name: "FK_Contracts_ContractStatuses",
                        column: x => x.ID_Contract_Status,
                        principalTable: "ContractStatuses",
                        principalColumn: "ID_Contract_Status");
                    table.ForeignKey(
                        name: "FK_Contracts_CustomerSegments",
                        column: x => x.ID_Customer_Segment,
                        principalTable: "CustomerSegments",
                        principalColumn: "ID_Customer_Segment");
                    table.ForeignKey(
                        name: "FK_Contracts_Municipalities",
                        column: x => x.ID_Municipality,
                        principalTable: "Municipalities",
                        principalColumn: "ID_Municipality");
                    table.ForeignKey(
                        name: "FK_Contracts_PickupPoints",
                        column: x => x.ID_Pickup_Point_Preferred,
                        principalTable: "PickupPoints",
                        principalColumn: "ID_Pickup_Point");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IDX_Contracts_ID_Business_Type",
                table: "Contracts",
                column: "ID_Business_Type");

            migrationBuilder.CreateIndex(
                name: "IDX_Contracts_ID_Contract_Status",
                table: "Contracts",
                column: "ID_Contract_Status");

            migrationBuilder.CreateIndex(
                name: "IDX_Contracts_ID_Customer_Segment",
                table: "Contracts",
                column: "ID_Customer_Segment");

            migrationBuilder.CreateIndex(
                name: "IDX_Contracts_ID_Municipality_ID_Contract_Status",
                table: "Contracts",
                columns: new[] { "ID_Municipality", "ID_Contract_Status" });

            migrationBuilder.CreateIndex(
                name: "IDX_Contracts_ID_Pickup_Point_Preferred",
                table: "Contracts",
                column: "ID_Pickup_Point_Preferred");

            migrationBuilder.CreateIndex(
                name: "IDX_Contracts_National_ID",
                table: "Contracts",
                column: "National_ID");

            migrationBuilder.CreateIndex(
                name: "UK_Contracts_Contract_Number_Active_Unique_Marker",
                table: "Contracts",
                columns: new[] { "Contract_Number", "Active_Unique_Marker" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UK_Contracts_Idempotency_Key",
                table: "Contracts",
                column: "Idempotency_Key",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ContractNumberSequences");

            migrationBuilder.DropTable(
                name: "Contracts");
        }
    }
}
