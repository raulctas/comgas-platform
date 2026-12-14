using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Comgas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEnumerationTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "BusinessTypes",
                columns: table => new
                {
                    ID_Business_Type = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Business_Type_Code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Business_Type_Description = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BusinessTypes", x => x.ID_Business_Type);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ComplaintStatuses",
                columns: table => new
                {
                    ID_Complaint_Status = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Complaint_Status_Code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Complaint_Status_Description = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComplaintStatuses", x => x.ID_Complaint_Status);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ComplaintTypes",
                columns: table => new
                {
                    ID_Complaint_Type = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Complaint_Type_Code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Complaint_Type_Description = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComplaintTypes", x => x.ID_Complaint_Type);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ContactChannels",
                columns: table => new
                {
                    ID_Contact_Channel = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Contact_Channel_Code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Contact_Channel_Description = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContactChannels", x => x.ID_Contact_Channel);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ContactResults",
                columns: table => new
                {
                    ID_Contact_Result = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Contact_Result_Code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Contact_Result_Description = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContactResults", x => x.ID_Contact_Result);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ContractStatuses",
                columns: table => new
                {
                    ID_Contract_Status = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Contract_Status_Code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Contract_Status_Description = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContractStatuses", x => x.ID_Contract_Status);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "CustomerSegments",
                columns: table => new
                {
                    ID_Customer_Segment = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Customer_Segment_Code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Customer_Segment_Description = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerSegments", x => x.ID_Customer_Segment);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "DeliveryCylinderDirections",
                columns: table => new
                {
                    ID_Delivery_Cylinder_Direction = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Delivery_Cylinder_Direction_Code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Delivery_Cylinder_Direction_Description = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeliveryCylinderDirections", x => x.ID_Delivery_Cylinder_Direction);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ElectronicInvoiceStatuses",
                columns: table => new
                {
                    ID_Electronic_Invoice_Status = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Electronic_Invoice_Status_Code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Electronic_Invoice_Status_Description = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ElectronicInvoiceStatuses", x => x.ID_Electronic_Invoice_Status);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "InvoiceKinds",
                columns: table => new
                {
                    ID_Invoice_Kind = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Invoice_Kind_Code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Invoice_Kind_Description = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceKinds", x => x.ID_Invoice_Kind);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "OrderEventTypes",
                columns: table => new
                {
                    ID_Order_Event_Type = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Order_Event_Type_Code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Order_Event_Type_Description = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderEventTypes", x => x.ID_Order_Event_Type);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "OrderStatuses",
                columns: table => new
                {
                    ID_Order_Status = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Order_Status_Code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Order_Status_Description = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderStatuses", x => x.ID_Order_Status);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "OutboxEmailStatuses",
                columns: table => new
                {
                    ID_Outbox_Email_Status = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Outbox_Email_Status_Code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Outbox_Email_Status_Description = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutboxEmailStatuses", x => x.ID_Outbox_Email_Status);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "PaymentKinds",
                columns: table => new
                {
                    ID_Payment_Kind = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Payment_Kind_Code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Payment_Kind_Description = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentKinds", x => x.ID_Payment_Kind);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "PaymentProviders",
                columns: table => new
                {
                    ID_Payment_Provider = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Payment_Provider_Code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Payment_Provider_Description = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentProviders", x => x.ID_Payment_Provider);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "PaymentStatuses",
                columns: table => new
                {
                    ID_Payment_Status = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Payment_Status_Code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Payment_Status_Description = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentStatuses", x => x.ID_Payment_Status);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ProductTypes",
                columns: table => new
                {
                    ID_Product_Type = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Product_Type_Code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Product_Type_Description = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductTypes", x => x.ID_Product_Type);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "WeekDays",
                columns: table => new
                {
                    ID_Week_Day = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    Week_Day_Code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Week_Day_Description = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeekDays", x => x.ID_Week_Day);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.InsertData(
                table: "BusinessTypes",
                columns: new[] { "ID_Business_Type", "Business_Type_Code", "Business_Type_Description" },
                values: new object[,]
                {
                    { (byte)1, "Mipyme", "Mipyme" },
                    { (byte)2, "SelfEmployed", "Self employed" },
                    { (byte)3, "Church", "Church" },
                    { (byte)4, "Hostel", "Hostel" },
                    { (byte)5, "Restaurant", "Restaurant" },
                    { (byte)6, "ForeignCompany", "Foreign company" },
                    { (byte)7, "Other", "Other" }
                });

            migrationBuilder.InsertData(
                table: "ComplaintStatuses",
                columns: new[] { "ID_Complaint_Status", "Complaint_Status_Code", "Complaint_Status_Description" },
                values: new object[,]
                {
                    { (byte)1, "Open", "Open" },
                    { (byte)2, "Answered", "Answered" },
                    { (byte)3, "Closed", "Closed" }
                });

            migrationBuilder.InsertData(
                table: "ComplaintTypes",
                columns: new[] { "ID_Complaint_Type", "Complaint_Type_Code", "Complaint_Type_Description" },
                values: new object[,]
                {
                    { (byte)1, "Contact", "Contact" },
                    { (byte)2, "Complaint", "Complaint" },
                    { (byte)3, "Suggestion", "Suggestion" }
                });

            migrationBuilder.InsertData(
                table: "ContactChannels",
                columns: new[] { "ID_Contact_Channel", "Contact_Channel_Code", "Contact_Channel_Description" },
                values: new object[,]
                {
                    { (byte)1, "Phone", "Phone" },
                    { (byte)2, "Email", "Email" },
                    { (byte)3, "WhatsApp", "Whats app" }
                });

            migrationBuilder.InsertData(
                table: "ContactResults",
                columns: new[] { "ID_Contact_Result", "Contact_Result_Code", "Contact_Result_Description" },
                values: new object[,]
                {
                    { (byte)1, "Reached", "Reached" },
                    { (byte)2, "NoAnswer", "No answer" },
                    { (byte)3, "WrongNumber", "Wrong number" },
                    { (byte)4, "WillCollect", "Will collect" }
                });

            migrationBuilder.InsertData(
                table: "ContractStatuses",
                columns: new[] { "ID_Contract_Status", "Contract_Status_Code", "Contract_Status_Description" },
                values: new object[,]
                {
                    { (byte)1, "Active", "Active" },
                    { (byte)2, "Suspended", "Suspended" },
                    { (byte)3, "Terminated", "Terminated" }
                });

            migrationBuilder.InsertData(
                table: "CustomerSegments",
                columns: new[] { "ID_Customer_Segment", "Customer_Segment_Code", "Customer_Segment_Description" },
                values: new object[,]
                {
                    { (byte)1, "Family", "Family" },
                    { (byte)2, "Business", "Business" }
                });

            migrationBuilder.InsertData(
                table: "DeliveryCylinderDirections",
                columns: new[] { "ID_Delivery_Cylinder_Direction", "Delivery_Cylinder_Direction_Code", "Delivery_Cylinder_Direction_Description" },
                values: new object[,]
                {
                    { (byte)1, "Delivered", "Delivered" },
                    { (byte)2, "Returned", "Returned" },
                    { (byte)3, "ReplacementDelivered", "Replacement delivered" },
                    { (byte)4, "ReplacementReturned", "Replacement returned" }
                });

            migrationBuilder.InsertData(
                table: "ElectronicInvoiceStatuses",
                columns: new[] { "ID_Electronic_Invoice_Status", "Electronic_Invoice_Status_Code", "Electronic_Invoice_Status_Description" },
                values: new object[,]
                {
                    { (byte)1, "Pending", "Pending" },
                    { (byte)2, "Accepted", "Accepted" },
                    { (byte)3, "AcceptedWithConditions", "Accepted with conditions" },
                    { (byte)4, "Rejected", "Rejected" }
                });

            migrationBuilder.InsertData(
                table: "InvoiceKinds",
                columns: new[] { "ID_Invoice_Kind", "Invoice_Kind_Code", "Invoice_Kind_Description" },
                values: new object[,]
                {
                    { (byte)1, "Invoice", "Invoice" },
                    { (byte)2, "CreditNote", "Credit note" }
                });

            migrationBuilder.InsertData(
                table: "OrderEventTypes",
                columns: new[] { "ID_Order_Event_Type", "Order_Event_Type_Code", "Order_Event_Type_Description" },
                values: new object[,]
                {
                    { (byte)1, "StatusChanged", "Status changed" },
                    { (byte)2, "Note", "Note" },
                    { (byte)3, "PickupPointChanged", "Pickup point changed" },
                    { (byte)4, "NotCollected", "Not collected" },
                    { (byte)5, "ContactAttempt", "Contact attempt" },
                    { (byte)6, "DeliveryRegistered", "Delivery registered" },
                    { (byte)7, "InvoiceIssued", "Invoice issued" },
                    { (byte)8, "AccessLinkResent", "Access link resent" },
                    { (byte)9, "Refund", "Refund" },
                    { (byte)10, "CylinderReplaced", "Cylinder replaced" }
                });

            migrationBuilder.InsertData(
                table: "OrderStatuses",
                columns: new[] { "ID_Order_Status", "Order_Status_Code", "Order_Status_Description" },
                values: new object[,]
                {
                    { (byte)1, "Placed", "Placed" },
                    { (byte)2, "Paid", "Paid" },
                    { (byte)3, "InWarehouse", "In warehouse" },
                    { (byte)4, "ReadyForPickup", "Ready for pickup" },
                    { (byte)5, "Delivered", "Delivered" },
                    { (byte)6, "Incident", "Incident" },
                    { (byte)7, "Cancelled", "Cancelled" },
                    { (byte)8, "Refunded", "Refunded" }
                });

            migrationBuilder.InsertData(
                table: "OutboxEmailStatuses",
                columns: new[] { "ID_Outbox_Email_Status", "Outbox_Email_Status_Code", "Outbox_Email_Status_Description" },
                values: new object[,]
                {
                    { (byte)1, "Pending", "Pending" },
                    { (byte)2, "Sent", "Sent" },
                    { (byte)3, "Failed", "Failed" }
                });

            migrationBuilder.InsertData(
                table: "PaymentKinds",
                columns: new[] { "ID_Payment_Kind", "Payment_Kind_Code", "Payment_Kind_Description" },
                values: new object[,]
                {
                    { (byte)1, "Payment", "Payment" },
                    { (byte)2, "Refund", "Refund" }
                });

            migrationBuilder.InsertData(
                table: "PaymentProviders",
                columns: new[] { "ID_Payment_Provider", "Payment_Provider_Code", "Payment_Provider_Description" },
                values: new object[] { (byte)1, "Fake", "Fake" });

            migrationBuilder.InsertData(
                table: "PaymentStatuses",
                columns: new[] { "ID_Payment_Status", "Payment_Status_Code", "Payment_Status_Description" },
                values: new object[,]
                {
                    { (byte)1, "Pending", "Pending" },
                    { (byte)2, "Succeeded", "Succeeded" },
                    { (byte)3, "Failed", "Failed" }
                });

            migrationBuilder.InsertData(
                table: "ProductTypes",
                columns: new[] { "ID_Product_Type", "Product_Type_Code", "Product_Type_Description" },
                values: new object[,]
                {
                    { (byte)1, "NewCylinderWithGas", "New cylinder with gas" },
                    { (byte)2, "Refill", "Refill" },
                    { (byte)3, "InstallationModule", "Installation module" }
                });

            migrationBuilder.InsertData(
                table: "WeekDays",
                columns: new[] { "ID_Week_Day", "Week_Day_Code", "Week_Day_Description" },
                values: new object[,]
                {
                    { (byte)1, "Monday", "Monday" },
                    { (byte)2, "Tuesday", "Tuesday" },
                    { (byte)3, "Wednesday", "Wednesday" },
                    { (byte)4, "Thursday", "Thursday" },
                    { (byte)5, "Friday", "Friday" },
                    { (byte)6, "Saturday", "Saturday" },
                    { (byte)7, "Sunday", "Sunday" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BusinessTypes");

            migrationBuilder.DropTable(
                name: "ComplaintStatuses");

            migrationBuilder.DropTable(
                name: "ComplaintTypes");

            migrationBuilder.DropTable(
                name: "ContactChannels");

            migrationBuilder.DropTable(
                name: "ContactResults");

            migrationBuilder.DropTable(
                name: "ContractStatuses");

            migrationBuilder.DropTable(
                name: "CustomerSegments");

            migrationBuilder.DropTable(
                name: "DeliveryCylinderDirections");

            migrationBuilder.DropTable(
                name: "ElectronicInvoiceStatuses");

            migrationBuilder.DropTable(
                name: "InvoiceKinds");

            migrationBuilder.DropTable(
                name: "OrderEventTypes");

            migrationBuilder.DropTable(
                name: "OrderStatuses");

            migrationBuilder.DropTable(
                name: "OutboxEmailStatuses");

            migrationBuilder.DropTable(
                name: "PaymentKinds");

            migrationBuilder.DropTable(
                name: "PaymentProviders");

            migrationBuilder.DropTable(
                name: "PaymentStatuses");

            migrationBuilder.DropTable(
                name: "ProductTypes");

            migrationBuilder.DropTable(
                name: "WeekDays");
        }
    }
}
