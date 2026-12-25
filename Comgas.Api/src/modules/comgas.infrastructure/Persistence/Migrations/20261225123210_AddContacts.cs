using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Comgas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddContacts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "ID_Municipality_Holder",
                table: "Orders",
                type: "binary(16)",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "binary(16)");

            migrationBuilder.AlterColumn<string>(
                name: "Holder_Phone",
                table: "Orders",
                type: "varchar(16)",
                maxLength: 16,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "varchar(16)",
                oldMaxLength: 16);

            migrationBuilder.AlterColumn<string>(
                name: "Holder_National_ID",
                table: "Orders",
                type: "char(11)",
                fixedLength: true,
                maxLength: 11,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "char(11)",
                oldFixedLength: true,
                oldMaxLength: 11);

            migrationBuilder.AddColumn<Guid>(
                name: "ID_Contact_Pickup",
                table: "Orders",
                type: "binary(16)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Pickup_Phone",
                table: "Orders",
                type: "varchar(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "Phone",
                table: "Contracts",
                type: "varchar(16)",
                maxLength: 16,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "varchar(16)",
                oldMaxLength: 16)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "National_ID",
                table: "Contracts",
                type: "char(11)",
                fixedLength: true,
                maxLength: 11,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "char(11)",
                oldFixedLength: true,
                oldMaxLength: 11)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<Guid>(
                name: "ID_Municipality",
                table: "Contracts",
                type: "binary(16)",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "binary(16)");

            migrationBuilder.AlterColumn<string>(
                name: "Address",
                table: "Contracts",
                type: "varchar(250)",
                maxLength: 250,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "varchar(250)",
                oldMaxLength: 250)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<Guid>(
                name: "ID_Contact_Preferred",
                table: "Contracts",
                type: "binary(16)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Contacts",
                columns: table => new
                {
                    ID_Contact = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_User_Owner = table.Column<Guid>(type: "binary(16)", nullable: false),
                    Full_Name = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    National_ID = table.Column<string>(type: "char(11)", fixedLength: true, maxLength: 11, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Phone = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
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
                    table.PrimaryKey("PK_Contacts", x => x.ID_Contact);
                    table.ForeignKey(
                        name: "FK_Contacts_Users",
                        column: x => x.ID_User_Owner,
                        principalTable: "Users",
                        principalColumn: "ID_User");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IDX_Contracts_ID_Contact_Preferred",
                table: "Contracts",
                column: "ID_Contact_Preferred");

            migrationBuilder.CreateIndex(
                name: "UK_Contacts_ID_User_Owner_National_ID_Active_Unique_Marker",
                table: "Contacts",
                columns: new[] { "ID_User_Owner", "National_ID", "Active_Unique_Marker" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Contracts_Contacts",
                table: "Contracts",
                column: "ID_Contact_Preferred",
                principalTable: "Contacts",
                principalColumn: "ID_Contact");

            MoveData(migrationBuilder);

            migrationBuilder.AlterColumn<string>(
                name: "Pickup_National_ID",
                table: "Orders",
                type: "char(11)",
                fixedLength: true,
                maxLength: 11,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "char(11)",
                oldFixedLength: true,
                oldMaxLength: 11,
                oldNullable: true)
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "Pickup_Full_Name",
                table: "Orders",
                type: "varchar(120)",
                maxLength: 120,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(120)",
                oldMaxLength: 120,
                oldNullable: true)
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "UK_Contracts_ID_User_Owner_Active_Unique_Marker",
                table: "Contracts",
                columns: new[] { "ID_User_Owner", "Active_Unique_Marker" },
                unique: true);

            migrationBuilder.DropIndex(
                name: "IDX_Contracts_ID_User_Owner",
                table: "Contracts");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Contracts_Contacts",
                table: "Contracts");

            migrationBuilder.DropTable(
                name: "Contacts");

            migrationBuilder.DropIndex(
                name: "IDX_Contracts_ID_Contact_Preferred",
                table: "Contracts");

            migrationBuilder.CreateIndex(
                name: "IDX_Contracts_ID_User_Owner",
                table: "Contracts",
                column: "ID_User_Owner");

            migrationBuilder.DropIndex(
                name: "UK_Contracts_ID_User_Owner_Active_Unique_Marker",
                table: "Contracts");

            migrationBuilder.DropColumn(
                name: "ID_Contact_Pickup",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "Pickup_Phone",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "ID_Contact_Preferred",
                table: "Contracts");

            migrationBuilder.AlterColumn<string>(
                name: "Pickup_National_ID",
                table: "Orders",
                type: "char(11)",
                fixedLength: true,
                maxLength: 11,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "char(11)",
                oldFixedLength: true,
                oldMaxLength: 11)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "Pickup_Full_Name",
                table: "Orders",
                type: "varchar(120)",
                maxLength: 120,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "varchar(120)",
                oldMaxLength: 120)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<Guid>(
                name: "ID_Municipality_Holder",
                table: "Orders",
                type: "binary(16)",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "binary(16)",
                oldNullable: true);

            migrationBuilder.UpdateData(
                table: "Orders",
                keyColumn: "Holder_Phone",
                keyValue: null,
                column: "Holder_Phone",
                value: "");

            migrationBuilder.AlterColumn<string>(
                name: "Holder_Phone",
                table: "Orders",
                type: "varchar(16)",
                maxLength: 16,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(16)",
                oldMaxLength: 16,
                oldNullable: true);

            migrationBuilder.UpdateData(
                table: "Orders",
                keyColumn: "Holder_National_ID",
                keyValue: null,
                column: "Holder_National_ID",
                value: "");

            migrationBuilder.AlterColumn<string>(
                name: "Holder_National_ID",
                table: "Orders",
                type: "char(11)",
                fixedLength: true,
                maxLength: 11,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "char(11)",
                oldFixedLength: true,
                oldMaxLength: 11,
                oldNullable: true);

            migrationBuilder.UpdateData(
                table: "Contracts",
                keyColumn: "Phone",
                keyValue: null,
                column: "Phone",
                value: "");

            migrationBuilder.AlterColumn<string>(
                name: "Phone",
                table: "Contracts",
                type: "varchar(16)",
                maxLength: 16,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(16)",
                oldMaxLength: 16,
                oldNullable: true)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.UpdateData(
                table: "Contracts",
                keyColumn: "National_ID",
                keyValue: null,
                column: "National_ID",
                value: "");

            migrationBuilder.AlterColumn<string>(
                name: "National_ID",
                table: "Contracts",
                type: "char(11)",
                fixedLength: true,
                maxLength: 11,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "char(11)",
                oldFixedLength: true,
                oldMaxLength: 11,
                oldNullable: true)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<Guid>(
                name: "ID_Municipality",
                table: "Contracts",
                type: "binary(16)",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "binary(16)",
                oldNullable: true);

            migrationBuilder.UpdateData(
                table: "Contracts",
                keyColumn: "Address",
                keyValue: null,
                column: "Address",
                value: "");

            migrationBuilder.AlterColumn<string>(
                name: "Address",
                table: "Contracts",
                type: "varchar(250)",
                maxLength: 250,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(250)",
                oldMaxLength: 250,
                oldNullable: true)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");
        }

        /// <summary>
        /// Cada cuenta se queda con un contrato (activo antes que suspendido, de negocio antes que de familia, y el más
        /// antiguo) y sus titulares pasan a ser contactos. Los pedidos y los cilindros de los demás contratos pasan al que
        /// queda. Los pedidos ya hechos conservan quién los recoge, con el teléfono del titular.
        /// </summary>
        private static void MoveData(MigrationBuilder migrationBuilder)
        {
            const string Kept = """
                SELECT `ID_Contract`, FIRST_VALUE(`ID_Contract`) OVER (
                    PARTITION BY `ID_User_Owner`
                    ORDER BY `ID_Contract_Status` = 1 DESC, `ID_Customer_Segment` = 2 DESC, `Terms_Accepted_At`, `ID_Contract`) AS `ID_Contract_Kept`
                FROM `Contracts`
                WHERE `ID_User_Owner` IS NOT NULL AND `Deleted` = 0
                """;

            migrationBuilder.Sql("""
                INSERT INTO `Contacts` (`ID_Contact`, `ID_User_Owner`, `Full_Name`, `National_ID`, `Phone`, `Created_At`, `Deleted`)
                SELECT UUID_TO_BIN(UUID()), holder.`ID_User_Owner`, holder.`Holder_Full_Name`, holder.`National_ID`, holder.`Phone`, UTC_TIMESTAMP(6), 0
                FROM (
                    SELECT *, ROW_NUMBER() OVER (PARTITION BY `ID_User_Owner`, `National_ID` ORDER BY `Terms_Accepted_At` DESC) AS `Row_Number`
                    FROM `Contracts`
                    WHERE `ID_User_Owner` IS NOT NULL AND `Deleted` = 0
                ) AS holder
                WHERE holder.`Row_Number` = 1;
                """);
            migrationBuilder.Sql("""
                UPDATE `Orders`
                SET `Pickup_Phone` = `Holder_Phone`,
                    `Pickup_Full_Name` = COALESCE(`Pickup_Full_Name`, `Holder_Full_Name`),
                    `Pickup_National_ID` = COALESCE(`Pickup_National_ID`, `Holder_National_ID`);
                """);
            migrationBuilder.Sql("""
                UPDATE `Orders`
                JOIN `Contacts` ON `Contacts`.`ID_User_Owner` = `Orders`.`ID_User_Customer` AND `Contacts`.`National_ID` = `Orders`.`Pickup_National_ID`
                SET `Orders`.`ID_Contact_Pickup` = `Contacts`.`ID_Contact`;
                """);
            migrationBuilder.Sql($"UPDATE `Orders` JOIN ({Kept}) AS kept ON kept.`ID_Contract` = `Orders`.`ID_Contract` SET `Orders`.`ID_Contract` = kept.`ID_Contract_Kept`;");
            migrationBuilder.Sql($"UPDATE `Cylinders` JOIN ({Kept}) AS kept ON kept.`ID_Contract` = `Cylinders`.`ID_Contract` SET `Cylinders`.`ID_Contract` = kept.`ID_Contract_Kept`;");
            migrationBuilder.Sql($"UPDATE `Contracts` JOIN ({Kept}) AS kept ON kept.`ID_Contract` = `Contracts`.`ID_Contract` SET `Contracts`.`Deleted` = 1, `Contracts`.`Deleted_At` = UTC_TIMESTAMP(6) WHERE kept.`ID_Contract` <> kept.`ID_Contract_Kept`;");

            // El contrato que queda es del cliente, no de quien era su titular. Un teléfono sin prefijo de país no se copia.
            migrationBuilder.Sql("""
                UPDATE `Contracts` JOIN `Users` ON `Users`.`ID_User` = `Contracts`.`ID_User_Owner`
                SET `Contracts`.`Holder_Full_Name` = LEFT(`Users`.`Full_Name`, 120),
                    `Contracts`.`Email` = `Users`.`Email`,
                    `Contracts`.`National_ID` = NULL,
                    `Contracts`.`Phone` = IF(REGEXP_REPLACE(`Users`.`Phone`, '[ ()-]', '') REGEXP '^[+][1-9][0-9]{6,14}$', REGEXP_REPLACE(`Users`.`Phone`, '[ ()-]', ''), NULL)
                WHERE `Contracts`.`Deleted` = 0;
                """);
        }
    }
}
