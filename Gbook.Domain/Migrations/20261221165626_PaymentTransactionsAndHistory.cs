using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PooshakAhmadi.Domain.Migrations
{
    /// <inheritdoc />
    public partial class PaymentTransactionsAndHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PaymentTransactions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<int>(type: "int", nullable: false),
                    OperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Gateway = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    IsSandbox = table.Column<bool>(type: "bit", nullable: false),
                    Authority = table.Column<string>(type: "varchar(128)", unicode: false, maxLength: 128, nullable: true),
                    RefId = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    OrderAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Amount = table.Column<long>(type: "bigint", nullable: false),
                    Currency = table.Column<string>(type: "char(3)", nullable: false),
                    Fee = table.Column<long>(type: "bigint", nullable: true),
                    FeeType = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: true),
                    CardPan = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: true),
                    CardHash = table.Column<string>(type: "varchar(128)", unicode: false, maxLength: 128, nullable: true),
                    GatewayCode = table.Column<int>(type: "int", nullable: true),
                    GatewayMessage = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CallbackStatus = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: true),
                    RequestedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CallbackAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VerifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FinalizedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastInquiryAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NextInquiryAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    InquiryCount = table.Column<int>(type: "int", nullable: false),
                    VerificationCount = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentTransactions", x => x.Id);
                    table.CheckConstraint("CK_PaymentTransactions_Amount", "[Currency] = 'IRR' AND [OrderAmount] > 0 AND [Amount] = [OrderAmount] * 10 AND [Fee] >= 0");
                    table.CheckConstraint("CK_PaymentTransactions_Completed", "[Status] <> 7 OR ([FinalizedAt] IS NOT NULL AND [FinalizedAt] >= [VerifiedAt])");
                    table.CheckConstraint("CK_PaymentTransactions_Counts", "[InquiryCount] >= 0 AND [VerificationCount] >= 0");
                    table.CheckConstraint("CK_PaymentTransactions_Dates", "[ExpiresAt] > [CreatedAt] AND [RequestedAt] >= [CreatedAt] AND [CallbackAt] >= [CreatedAt] AND [VerifiedAt] >= [CreatedAt] AND [FinalizedAt] >= [CreatedAt] AND [NextInquiryAt] >= [LastInquiryAt]");
                    table.CheckConstraint("CK_PaymentTransactions_Identifiers", "[OperationId] <> '00000000-0000-0000-0000-000000000000' AND LEN([Gateway]) > 0 AND LEN([Authority]) > 0 AND LEN([RefId]) > 0");
                    table.CheckConstraint("CK_PaymentTransactions_MaskedPan", "[CardPan] LIKE '%*%'");
                    table.CheckConstraint("CK_PaymentTransactions_Status", "[Status] BETWEEN 1 AND 12");
                    table.CheckConstraint("CK_PaymentTransactions_Verified", "([Status] NOT IN (6,7) AND [VerifiedAt] IS NULL) OR ([VerifiedAt] IS NOT NULL AND LEN(ISNULL([RefId], '')) > 0)");
                    table.ForeignKey(
                        name: "FK_PaymentTransactions_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PaymentTransactionHistories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PaymentTransactionId = table.Column<int>(type: "int", nullable: false),
                    EventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventType = table.Column<int>(type: "int", nullable: false),
                    PreviousStatus = table.Column<int>(type: "int", nullable: true),
                    NewStatus = table.Column<int>(type: "int", nullable: false),
                    ActorUserId = table.Column<int>(type: "int", nullable: true),
                    ActorType = table.Column<int>(type: "int", nullable: false),
                    GatewayCode = table.Column<int>(type: "int", nullable: true),
                    GatewayStatus = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentTransactionHistories", x => x.Id);
                    table.CheckConstraint("CK_PaymentTransactionHistories_Actor", "[ActorType] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_PaymentTransactionHistories_Event", "[EventId] <> '00000000-0000-0000-0000-000000000000' AND [EventType] BETWEEN 1 AND 20");
                    table.CheckConstraint("CK_PaymentTransactionHistories_Status", "[PreviousStatus] BETWEEN 1 AND 12 AND [NewStatus] BETWEEN 1 AND 12");
                    table.ForeignKey(
                        name: "FK_PaymentTransactionHistories_AspNetUsers_ActorUserId",
                        column: x => x.ActorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentTransactionHistories_PaymentTransactions_PaymentTransactionId",
                        column: x => x.PaymentTransactionId,
                        principalTable: "PaymentTransactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactionHistories_ActorUserId_CreatedAt",
                table: "PaymentTransactionHistories",
                columns: new[] { "ActorUserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactionHistories_EventId",
                table: "PaymentTransactionHistories",
                column: "EventId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactionHistories_PaymentTransactionId_CreatedAt_Id",
                table: "PaymentTransactionHistories",
                columns: new[] { "PaymentTransactionId", "CreatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_Gateway_IsSandbox_Authority",
                table: "PaymentTransactions",
                columns: new[] { "Gateway", "IsSandbox", "Authority" },
                unique: true,
                filter: "[Authority] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_Gateway_IsSandbox_CreatedAt",
                table: "PaymentTransactions",
                columns: new[] { "Gateway", "IsSandbox", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_Gateway_IsSandbox_RefId",
                table: "PaymentTransactions",
                columns: new[] { "Gateway", "IsSandbox", "RefId" },
                unique: true,
                filter: "[RefId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_OperationId",
                table: "PaymentTransactions",
                column: "OperationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_OrderId_CreatedAt",
                table: "PaymentTransactions",
                columns: new[] { "OrderId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_Status_NextInquiryAt",
                table: "PaymentTransactions",
                columns: new[] { "Status", "NextInquiryAt" });

            migrationBuilder.CreateIndex(
                name: "UX_PaymentTransactions_ActiveOrder",
                table: "PaymentTransactions",
                column: "OrderId",
                unique: true,
                filter: "[Status] IN (1,2,3,4,5,6,11)");

            migrationBuilder.CreateIndex(
                name: "UX_PaymentTransactions_CompletedOrder",
                table: "PaymentTransactions",
                column: "OrderId",
                unique: true,
                filter: "[Status] = 7");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PaymentTransactionHistories");

            migrationBuilder.DropTable(
                name: "PaymentTransactions");
        }
    }
}
