using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SweetCreamAndGrill.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderManagementAndNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CashConfirmedBy",
                schema: "payments",
                table: "Payments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CancellationRequestedBy",
                schema: "orders",
                table: "Orders",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "TrackingVersion",
                schema: "orders",
                table: "Orders",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateTable(
                name: "OrderNotifications",
                schema: "orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RestaurantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Payload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Due = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Processed = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    Lease = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Failure = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderNotifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderNotifications_Orders_OrderId",
                        column: x => x.OrderId,
                        principalSchema: "orders",
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OrderNotifications_Due",
                schema: "orders",
                table: "OrderNotifications",
                column: "Due",
                filter: "[Processed] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_OrderNotifications_OrderId_Version",
                schema: "orders",
                table: "OrderNotifications",
                columns: new[] { "OrderId", "Version" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrderNotifications",
                schema: "orders");

            migrationBuilder.DropColumn(
                name: "CashConfirmedBy",
                schema: "payments",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "CancellationRequestedBy",
                schema: "orders",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "TrackingVersion",
                schema: "orders",
                table: "Orders");
        }
    }
}
