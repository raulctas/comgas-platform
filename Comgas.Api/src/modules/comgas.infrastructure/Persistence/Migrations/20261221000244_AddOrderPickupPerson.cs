using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Comgas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderPickupPerson : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Pickup_Full_Name",
                table: "Orders",
                type: "varchar(120)",
                maxLength: 120,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "Pickup_National_ID",
                table: "Orders",
                type: "char(11)",
                fixedLength: true,
                maxLength: 11,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Pickup_Full_Name",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "Pickup_National_ID",
                table: "Orders");
        }
    }
}
