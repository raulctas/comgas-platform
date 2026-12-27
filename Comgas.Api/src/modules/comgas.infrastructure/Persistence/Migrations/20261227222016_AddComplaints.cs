using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Comgas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddComplaints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Complaints",
                columns: table => new
                {
                    ID_Complaint = table.Column<Guid>(type: "binary(16)", nullable: false),
                    Tracking_Code = table.Column<string>(type: "char(8)", fixedLength: true, maxLength: 8, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ID_Complaint_Type = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    ID_Complaint_Status = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    ID_Pickup_Point = table.Column<Guid>(type: "binary(16)", nullable: true),
                    Reservation_Code = table.Column<string>(type: "char(10)", fixedLength: true, maxLength: 10, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Message = table.Column<string>(type: "varchar(4000)", maxLength: 4000, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Sender_Name = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Sender_Email = table.Column<string>(type: "varchar(254)", maxLength: 254, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Language_Code = table.Column<string>(type: "char(2)", fixedLength: true, maxLength: 2, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Answered_At = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Answered_By = table.Column<Guid>(type: "binary(16)", nullable: true),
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
                    table.PrimaryKey("PK_Complaints", x => x.ID_Complaint);
                    table.ForeignKey(
                        name: "FK_Complaints_ComplaintStatuses",
                        column: x => x.ID_Complaint_Status,
                        principalTable: "ComplaintStatuses",
                        principalColumn: "ID_Complaint_Status");
                    table.ForeignKey(
                        name: "FK_Complaints_ComplaintTypes",
                        column: x => x.ID_Complaint_Type,
                        principalTable: "ComplaintTypes",
                        principalColumn: "ID_Complaint_Type");
                    table.ForeignKey(
                        name: "FK_Complaints_PickupPoints",
                        column: x => x.ID_Pickup_Point,
                        principalTable: "PickupPoints",
                        principalColumn: "ID_Pickup_Point");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IDX_Complaints_Created_At",
                table: "Complaints",
                column: "Created_At");

            migrationBuilder.CreateIndex(
                name: "IDX_Complaints_ID_Complaint_Status",
                table: "Complaints",
                column: "ID_Complaint_Status");

            migrationBuilder.CreateIndex(
                name: "IDX_Complaints_ID_Complaint_Type",
                table: "Complaints",
                column: "ID_Complaint_Type");

            migrationBuilder.CreateIndex(
                name: "IDX_Complaints_ID_Pickup_Point",
                table: "Complaints",
                column: "ID_Pickup_Point");

            migrationBuilder.CreateIndex(
                name: "UK_Complaints_Tracking_Code",
                table: "Complaints",
                column: "Tracking_Code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Complaints");
        }
    }
}
