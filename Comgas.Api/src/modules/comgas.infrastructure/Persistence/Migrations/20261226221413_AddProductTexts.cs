using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Comgas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProductTexts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Products",
                type: "varchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Description_English",
                table: "Products",
                type: "varchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Product_Name_English",
                table: "Products",
                type: "varchar(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Product_Name_English",
                table: "OrderLines",
                type: "varchar(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            // Los textos que hasta ahora llevaba escritos la web.
            migrationBuilder.Sql(
                "UPDATE Products SET Product_Name = 'Cilindro nuevo con gas', Product_Name_English = 'New cylinder with gas', "
                + "Description = 'Un cilindro nuevo con 10 kg de gas licuado. El cilindro pasa a ser tuyo.', "
                + "Description_English = 'A new cylinder with 10 kg of LPG. The cylinder becomes yours.' WHERE Slug = 'cilindro-nuevo-10kg';");
            migrationBuilder.Sql("UPDATE OrderLines SET Product_Name_English = 'New cylinder with gas' WHERE Product_Slug = 'cilindro-nuevo-10kg';");

            migrationBuilder.Sql(
                "UPDATE Products SET Product_Name = 'Recarga de 10 kg', Product_Name_English = '10 kg refill', "
                + "Description = 'Entregas tu cilindro vacío y te llevas uno lleno. Solo pagas el gas.', "
                + "Description_English = 'Hand in your empty cylinder and take a full one. You only pay for the gas.' WHERE Slug = 'recarga-10kg';");
            migrationBuilder.Sql("UPDATE OrderLines SET Product_Name_English = '10 kg refill' WHERE Product_Slug = 'recarga-10kg';");

            migrationBuilder.Sql(
                "UPDATE Products SET Product_Name = 'Módulo de instalación', Product_Name_English = 'Installation kit', "
                + "Description = 'El módulo para conectar el cilindro a tu cocina con seguridad.', "
                + "Description_English = 'The kit to connect the cylinder to your stove safely.' WHERE Slug = 'modulo-instalacion';");
            migrationBuilder.Sql("UPDATE OrderLines SET Product_Name_English = 'Installation kit' WHERE Product_Slug = 'modulo-instalacion';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Description",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Description_English",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Product_Name_English",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Product_Name_English",
                table: "OrderLines");
        }
    }
}
