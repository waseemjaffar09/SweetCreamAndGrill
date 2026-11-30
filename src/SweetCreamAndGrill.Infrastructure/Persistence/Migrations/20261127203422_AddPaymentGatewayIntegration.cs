using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SweetCreamAndGrill.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentGatewayIntegration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_OrderStatusHistory_NewStatus",
                schema: "orders",
                table: "OrderStatusHistory");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrderStatusHistory_PreviousStatus",
                schema: "orders",
                table: "OrderStatusHistory");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Orders_OrderStatus",
                schema: "orders",
                table: "Orders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Coupons_MaximumUsageCount",
                schema: "promotions",
                table: "Coupons");

            migrationBuilder.DropIndex(
                name: "IX_CheckoutReceipts_CartId",
                schema: "orders",
                table: "CheckoutReceipts");

            migrationBuilder.AddColumn<string>(
                name: "KeyHash",
                schema: "payments",
                table: "Refunds",
                type: "varchar(64)",
                unicode: false,
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RequestedBy",
                schema: "payments",
                table: "Refunds",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ExpiresAtUtc",
                schema: "payments",
                table: "Payments",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReconciliationIssue",
                schema: "payments",
                table: "Payments",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReservedCount",
                schema: "promotions",
                table: "Coupons",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "CouponReserved",
                schema: "orders",
                table: "CheckoutReceipts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "Released",
                schema: "orders",
                table: "CheckoutReceipts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "PaymentLocked",
                schema: "cart",
                table: "Carts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "StripeWebhookEvents",
                schema: "payments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventId = table.Column<string>(type: "varchar(255)", unicode: false, maxLength: 255, nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ReceivedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PaymentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StripeWebhookEvents", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Refunds_PaymentId_KeyHash",
                schema: "payments",
                table: "Refunds",
                columns: new[] { "PaymentId", "KeyHash" },
                unique: true,
                filter: "[KeyHash] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_ExpiresAtUtc",
                schema: "payments",
                table: "Payments",
                column: "ExpiresAtUtc",
                filter: "[ExpiresAtUtc] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrderStatusHistory_NewStatus",
                schema: "orders",
                table: "OrderStatusHistory",
                sql: "[NewStatus] BETWEEN 1 AND 10");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrderStatusHistory_PreviousStatus",
                schema: "orders",
                table: "OrderStatusHistory",
                sql: "[PreviousStatus] IS NULL OR [PreviousStatus] BETWEEN 1 AND 10");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Orders_OrderStatus",
                schema: "orders",
                table: "Orders",
                sql: "[OrderStatus] BETWEEN 1 AND 10");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Coupons_MaximumUsageCount",
                schema: "promotions",
                table: "Coupons",
                sql: "[ReservedCount] >= 0 AND ([MaximumUsageCount] IS NULL OR ([MaximumUsageCount] > 0 AND CAST([UsageCount] AS bigint) + [ReservedCount] <= [MaximumUsageCount]))");

            migrationBuilder.CreateIndex(
                name: "IX_CheckoutReceipts_CartId",
                schema: "orders",
                table: "CheckoutReceipts",
                column: "CartId",
                unique: true,
                filter: "[Released] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_CheckoutReceipts_CartId_KeyHash",
                schema: "orders",
                table: "CheckoutReceipts",
                columns: new[] { "CartId", "KeyHash" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StripeWebhookEvents_EventId",
                schema: "payments",
                table: "StripeWebhookEvents",
                column: "EventId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StripeWebhookEvents",
                schema: "payments");

            migrationBuilder.DropIndex(
                name: "IX_Refunds_PaymentId_KeyHash",
                schema: "payments",
                table: "Refunds");

            migrationBuilder.DropIndex(
                name: "IX_Payments_ExpiresAtUtc",
                schema: "payments",
                table: "Payments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrderStatusHistory_NewStatus",
                schema: "orders",
                table: "OrderStatusHistory");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrderStatusHistory_PreviousStatus",
                schema: "orders",
                table: "OrderStatusHistory");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Orders_OrderStatus",
                schema: "orders",
                table: "Orders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Coupons_MaximumUsageCount",
                schema: "promotions",
                table: "Coupons");

            migrationBuilder.DropIndex(
                name: "IX_CheckoutReceipts_CartId",
                schema: "orders",
                table: "CheckoutReceipts");

            migrationBuilder.DropIndex(
                name: "IX_CheckoutReceipts_CartId_KeyHash",
                schema: "orders",
                table: "CheckoutReceipts");

            migrationBuilder.DropColumn(
                name: "KeyHash",
                schema: "payments",
                table: "Refunds");

            migrationBuilder.DropColumn(
                name: "RequestedBy",
                schema: "payments",
                table: "Refunds");

            migrationBuilder.DropColumn(
                name: "ExpiresAtUtc",
                schema: "payments",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "ReconciliationIssue",
                schema: "payments",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "ReservedCount",
                schema: "promotions",
                table: "Coupons");

            migrationBuilder.DropColumn(
                name: "CouponReserved",
                schema: "orders",
                table: "CheckoutReceipts");

            migrationBuilder.DropColumn(
                name: "Released",
                schema: "orders",
                table: "CheckoutReceipts");

            migrationBuilder.DropColumn(
                name: "PaymentLocked",
                schema: "cart",
                table: "Carts");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrderStatusHistory_NewStatus",
                schema: "orders",
                table: "OrderStatusHistory",
                sql: "[NewStatus] BETWEEN 1 AND 9");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrderStatusHistory_PreviousStatus",
                schema: "orders",
                table: "OrderStatusHistory",
                sql: "[PreviousStatus] IS NULL OR [PreviousStatus] BETWEEN 1 AND 9");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Orders_OrderStatus",
                schema: "orders",
                table: "Orders",
                sql: "[OrderStatus] BETWEEN 1 AND 9");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Coupons_MaximumUsageCount",
                schema: "promotions",
                table: "Coupons",
                sql: "[MaximumUsageCount] IS NULL OR ([MaximumUsageCount] > 0 AND [UsageCount] <= [MaximumUsageCount])");

            migrationBuilder.CreateIndex(
                name: "IX_CheckoutReceipts_CartId",
                schema: "orders",
                table: "CheckoutReceipts",
                column: "CartId",
                unique: true);
        }
    }
}
