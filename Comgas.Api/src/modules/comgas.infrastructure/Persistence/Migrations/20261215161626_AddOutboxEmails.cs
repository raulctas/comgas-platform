using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Comgas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOutboxEmails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OutboxEmails",
                columns: table => new
                {
                    ID_Outbox_Email = table.Column<Guid>(type: "binary(16)", nullable: false),
                    Recipient_Email = table.Column<string>(type: "varchar(254)", maxLength: 254, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Template_Code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Language_Code = table.Column<string>(type: "char(2)", fixedLength: true, maxLength: 2, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Template_Data = table.Column<string>(type: "json", maxLength: 255, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Attachment_Kind = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Correlation_ID = table.Column<string>(type: "char(32)", fixedLength: true, maxLength: 32, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ID_Outbox_Email_Status = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Attempts_Quantity = table.Column<int>(type: "int", nullable: false),
                    Last_Error = table.Column<string>(type: "varchar(2000)", maxLength: 2000, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Next_Attempt_At = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Sent_At = table.Column<DateTime>(type: "datetime(6)", nullable: true),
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
                    table.PrimaryKey("PK_OutboxEmails", x => x.ID_Outbox_Email);
                    table.ForeignKey(
                        name: "FK_OutboxEmails_OutboxEmailStatuses",
                        column: x => x.ID_Outbox_Email_Status,
                        principalTable: "OutboxEmailStatuses",
                        principalColumn: "ID_Outbox_Email_Status");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IDX_OutboxEmails_Correlation_ID",
                table: "OutboxEmails",
                column: "Correlation_ID");

            migrationBuilder.CreateIndex(
                name: "IDX_OutboxEmails_ID_Outbox_Email_Status_Created_At",
                table: "OutboxEmails",
                columns: new[] { "ID_Outbox_Email_Status", "Created_At" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OutboxEmails");
        }
    }
}
