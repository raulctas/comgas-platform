using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Comgas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddContractChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ContractChanges",
                columns: table => new
                {
                    ID_Contract_Change = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_Contract = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_Contract_Status = table.Column<byte>(type: "tinyint unsigned", nullable: true),
                    Changed_Fields = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Note = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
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
                    table.PrimaryKey("PK_ContractChanges", x => x.ID_Contract_Change);
                    table.ForeignKey(
                        name: "FK_ContractChanges_ContractStatuses",
                        column: x => x.ID_Contract_Status,
                        principalTable: "ContractStatuses",
                        principalColumn: "ID_Contract_Status");
                    table.ForeignKey(
                        name: "FK_ContractChanges_Contracts",
                        column: x => x.ID_Contract,
                        principalTable: "Contracts",
                        principalColumn: "ID_Contract");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IDX_ContractChanges_ID_Contract",
                table: "ContractChanges",
                column: "ID_Contract");

            migrationBuilder.CreateIndex(
                name: "IDX_ContractChanges_ID_Contract_Status",
                table: "ContractChanges",
                column: "ID_Contract_Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ContractChanges");
        }
    }
}
