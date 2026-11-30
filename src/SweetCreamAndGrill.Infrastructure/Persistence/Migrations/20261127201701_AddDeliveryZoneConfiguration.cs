using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SweetCreamAndGrill.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDeliveryZoneConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DeliveryCharges_DeliveryZoneId",
                schema: "delivery",
                table: "DeliveryCharges");

            migrationBuilder.AddColumn<string>(
                name: "AcceptedDeliveryTerms",
                schema: "cart",
                table: "Carts",
                type: "varchar(64)",
                unicode: false,
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeliveryPostcode",
                schema: "cart",
                table: "Carts",
                type: "varchar(8)",
                unicode: false,
                maxLength: 8,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryCharges_DeliveryZoneId",
                schema: "delivery",
                table: "DeliveryCharges",
                column: "DeliveryZoneId",
                unique: true,
                filter: "[IsActive] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DeliveryCharges_DeliveryZoneId",
                schema: "delivery",
                table: "DeliveryCharges");

            migrationBuilder.DropColumn(
                name: "AcceptedDeliveryTerms",
                schema: "cart",
                table: "Carts");

            migrationBuilder.DropColumn(
                name: "DeliveryPostcode",
                schema: "cart",
                table: "Carts");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryCharges_DeliveryZoneId",
                schema: "delivery",
                table: "DeliveryCharges",
                column: "DeliveryZoneId");
        }
    }
}
