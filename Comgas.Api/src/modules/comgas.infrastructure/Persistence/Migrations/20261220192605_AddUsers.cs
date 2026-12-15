using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Comgas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUsers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AccountRoles",
                columns: table => new
                {
                    ID_Account_Role = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Account_Role_Code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Account_Role_Description = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountRoles", x => x.ID_Account_Role);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    ID_User = table.Column<Guid>(type: "binary(16)", nullable: false),
                    Email = table.Column<string>(type: "varchar(254)", maxLength: 254, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Is_Email_Confirmed = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Password_Hash = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Full_Name = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ID_Account_Role = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Two_Factor_Secret = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Is_Two_Factor_Enabled = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Two_Factor_Last_Step = table.Column<long>(type: "bigint", nullable: true),
                    Language_Code = table.Column<string>(type: "char(2)", fixedLength: true, maxLength: 2, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Is_Active = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Failed_Login_Attempts = table.Column<int>(type: "int", nullable: false),
                    Locked_Until = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Last_Login_At = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Password_Token_Hash = table.Column<string>(type: "char(64)", fixedLength: true, maxLength: 64, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Password_Token_Expires_At = table.Column<DateTime>(type: "datetime(6)", nullable: true),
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
                    table.PrimaryKey("PK_Users", x => x.ID_User);
                    table.ForeignKey(
                        name: "FK_Users_AccountRoles",
                        column: x => x.ID_Account_Role,
                        principalTable: "AccountRoles",
                        principalColumn: "ID_Account_Role");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "UserSessions",
                columns: table => new
                {
                    ID_User_Session = table.Column<Guid>(type: "binary(16)", nullable: false),
                    ID_User = table.Column<Guid>(type: "binary(16)", nullable: false),
                    Session_Key_Hash = table.Column<string>(type: "char(64)", fixedLength: true, maxLength: 64, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Ticket_Data = table.Column<byte[]>(type: "varbinary(8000)", nullable: false),
                    Last_Activity_At = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    Expires_At = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    Absolute_Expires_At = table.Column<DateTime>(type: "datetime(6)", nullable: false),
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
                    table.PrimaryKey("PK_UserSessions", x => x.ID_User_Session);
                    table.ForeignKey(
                        name: "FK_UserSessions_Users",
                        column: x => x.ID_User,
                        principalTable: "Users",
                        principalColumn: "ID_User");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.InsertData(
                table: "AccountRoles",
                columns: new[] { "ID_Account_Role", "Account_Role_Code", "Account_Role_Description" },
                values: new object[,]
                {
                    { (byte)1, "Customer", "Customer" },
                    { (byte)2, "Manager", "Manager" },
                    { (byte)3, "Administrator", "Administrator" }
                });

            migrationBuilder.CreateIndex(
                name: "IDX_Users_ID_Account_Role",
                table: "Users",
                column: "ID_Account_Role");

            migrationBuilder.CreateIndex(
                name: "UK_Users_Email_Active_Unique_Marker",
                table: "Users",
                columns: new[] { "Email", "Active_Unique_Marker" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IDX_UserSessions_ID_User",
                table: "UserSessions",
                column: "ID_User");

            migrationBuilder.CreateIndex(
                name: "UK_UserSessions_Session_Key_Hash",
                table: "UserSessions",
                column: "Session_Key_Hash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserSessions");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropTable(
                name: "AccountRoles");
        }
    }
}
