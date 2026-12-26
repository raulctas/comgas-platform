using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Comgas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderMessenger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ID_Contact_Messenger",
                table: "Orders",
                type: "binary(16)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Messenger_Full_Name",
                table: "Orders",
                type: "varchar(120)",
                maxLength: 120,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "Messenger_National_ID",
                table: "Orders",
                type: "char(11)",
                fixedLength: true,
                maxLength: 11,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "Messenger_Phone",
                table: "Orders",
                type: "varchar(16)",
                maxLength: 16,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ID_Contact_Messenger",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "Messenger_Full_Name",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "Messenger_National_ID",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "Messenger_Phone",
                table: "Orders");
        }
    }
}
