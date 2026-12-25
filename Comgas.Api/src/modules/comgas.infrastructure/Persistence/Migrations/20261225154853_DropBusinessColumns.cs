using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Comgas.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Borra lo que RemoveBusinessCustomers dejó sin uso: las columnas de negocio de Contracts y sus dos catálogos. Escrita
    /// a mano, porque el modelo ya no las tenía.
    /// </summary>
    public partial class DropBusinessColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_Contracts_BusinessTypes", table: "Contracts");
            migrationBuilder.DropForeignKey(name: "FK_Contracts_CustomerSegments", table: "Contracts");
            migrationBuilder.DropIndex(name: "IDX_Contracts_ID_Business_Type", table: "Contracts");
            migrationBuilder.DropIndex(name: "IDX_Contracts_ID_Customer_Segment", table: "Contracts");
            migrationBuilder.DropColumn(name: "Business_Name", table: "Contracts");
            migrationBuilder.DropColumn(name: "ID_Business_Type", table: "Contracts");
            migrationBuilder.DropColumn(name: "ID_Customer_Segment", table: "Contracts");
            migrationBuilder.DropColumn(name: "Tax_ID", table: "Contracts");
            migrationBuilder.DropTable(name: "BusinessTypes");
            migrationBuilder.DropTable(name: "CustomerSegments");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE TABLE `BusinessTypes` (`ID_Business_Type` tinyint unsigned NOT NULL, `Business_Type_Code` varchar(50) NOT NULL, `Business_Type_Description` varchar(100) NOT NULL, CONSTRAINT `PK_BusinessTypes` PRIMARY KEY (`ID_Business_Type`)) CHARACTER SET=utf8mb4");
            migrationBuilder.Sql("INSERT INTO `BusinessTypes` VALUES (1, 'Mipyme', 'Mipyme'), (2, 'SelfEmployed', 'Self employed'), (3, 'Church', 'Church'), (4, 'Hostel', 'Hostel'), (5, 'Restaurant', 'Restaurant'), (6, 'ForeignCompany', 'Foreign company'), (7, 'Other', 'Other')");
            migrationBuilder.Sql("CREATE TABLE `CustomerSegments` (`ID_Customer_Segment` tinyint unsigned NOT NULL, `Customer_Segment_Code` varchar(50) NOT NULL, `Customer_Segment_Description` varchar(100) NOT NULL, CONSTRAINT `PK_CustomerSegments` PRIMARY KEY (`ID_Customer_Segment`)) CHARACTER SET=utf8mb4");
            migrationBuilder.Sql("INSERT INTO `CustomerSegments` VALUES (1, 'Family', 'Family'), (2, 'Business', 'Business')");
            migrationBuilder.Sql("ALTER TABLE `Contracts` ADD `Business_Name` varchar(150) NULL, ADD `ID_Business_Type` tinyint unsigned NULL, ADD `ID_Customer_Segment` tinyint unsigned NOT NULL DEFAULT 1, ADD `Tax_ID` varchar(20) NULL");
            migrationBuilder.CreateIndex(name: "IDX_Contracts_ID_Business_Type", table: "Contracts", column: "ID_Business_Type");
            migrationBuilder.CreateIndex(name: "IDX_Contracts_ID_Customer_Segment", table: "Contracts", column: "ID_Customer_Segment");
            migrationBuilder.AddForeignKey(name: "FK_Contracts_BusinessTypes", table: "Contracts", column: "ID_Business_Type", principalTable: "BusinessTypes", principalColumn: "ID_Business_Type");
            migrationBuilder.AddForeignKey(name: "FK_Contracts_CustomerSegments", table: "Contracts", column: "ID_Customer_Segment", principalTable: "CustomerSegments", principalColumn: "ID_Customer_Segment");
        }
    }
}
