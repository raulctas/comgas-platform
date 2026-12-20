using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Comgas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddContractOwner : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ID_User_Owner",
                table: "Contracts",
                type: "binary(16)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IDX_Contracts_ID_User_Owner",
                table: "Contracts",
                column: "ID_User_Owner");

            migrationBuilder.AddForeignKey(
                name: "FK_Contracts_Users",
                table: "Contracts",
                column: "ID_User_Owner",
                principalTable: "Users",
                principalColumn: "ID_User");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Contracts_Users",
                table: "Contracts");

            migrationBuilder.DropIndex(
                name: "IDX_Contracts_ID_User_Owner",
                table: "Contracts");

            migrationBuilder.DropColumn(
                name: "ID_User_Owner",
                table: "Contracts");
        }
    }
}
