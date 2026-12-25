using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Comgas.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Ya no se distingue entre familias y negocios. Vacía los datos de negocio y deja de usar sus columnas, que se borran
    /// en otro despliegue para que la versión anterior siga funcionando: Business_Name, Tax_ID, ID_Business_Type e
    /// ID_Customer_Segment de Contracts, y las tablas BusinessTypes y CustomerSegments.
    /// </summary>
    public partial class RemoveBusinessCustomers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE `Contracts` SET `ID_Customer_Segment` = 1, `ID_Business_Type` = NULL, `Business_Name` = NULL, `Tax_ID` = NULL WHERE `ID_Customer_Segment` <> 1");
            migrationBuilder.Sql("ALTER TABLE `Contracts` ALTER COLUMN `ID_Customer_Segment` SET DEFAULT 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE `Contracts` ALTER COLUMN `ID_Customer_Segment` DROP DEFAULT");
        }
    }
}
