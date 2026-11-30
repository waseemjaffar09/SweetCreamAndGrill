using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SweetCreamAndGrill.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCheckoutAndOrderPlacement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "CheckoutOrderNumber",
                schema: "orders");

            migrationBuilder.CreateTable(
                name: "CheckoutReceipts",
                schema: "orders",
                columns: table => new
                {
                    OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CartId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Owner = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    KeyHash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    RequestHash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    GuestAccessHash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    GuestExpires = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    OfferId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CouponId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ZoneId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OfferName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    DiscountType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    CouponCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ZoneName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    MerchantJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CheckoutReceipts", x => x.OrderId);
                    table.ForeignKey(
                        name: "FK_CheckoutReceipts_Carts_CartId",
                        column: x => x.CartId,
                        principalSchema: "cart",
                        principalTable: "Carts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CheckoutReceipts_Orders_OrderId",
                        column: x => x.OrderId,
                        principalSchema: "orders",
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CheckoutReceipts_CartId",
                schema: "orders",
                table: "CheckoutReceipts",
                column: "CartId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CheckoutReceipts_GuestAccessHash",
                schema: "orders",
                table: "CheckoutReceipts",
                column: "GuestAccessHash",
                unique: true,
                filter: "[GuestAccessHash] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CheckoutReceipts",
                schema: "orders");

            migrationBuilder.DropSequence(
                name: "CheckoutOrderNumber",
                schema: "orders");
        }
    }
}
