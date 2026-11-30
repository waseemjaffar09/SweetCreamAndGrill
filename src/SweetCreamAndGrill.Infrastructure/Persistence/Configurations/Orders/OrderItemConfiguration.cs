using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Menus;
using SweetCreamAndGrill.Domain.Entities.Orders;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Orders;

internal sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("OrderItems", Schemas.Orders, t =>
        {
            t.HasCheckConstraint("CK_OrderItems_Quantity", "[Quantity] > 0");
            t.HasCheckConstraint(
                "CK_OrderItems_Prices",
                "[UnitPrice] >= 0 AND [ModifierTotal] >= 0 AND [TotalPrice] >= 0");
        });
        builder.ConfigureId();

        builder.Property(i => i.ProductName).IsRequired().HasMaxLength(ColumnLengths.Name);
        builder.Property(i => i.VariantName).HasMaxLength(ColumnLengths.Name);
        builder.Property(i => i.UnitPrice).IsMoney();
        builder.Property(i => i.ModifierTotal).IsMoney();
        builder.Property(i => i.TotalPrice).IsMoney();
        builder.Property(i => i.SpecialInstructions).HasMaxLength(ColumnLengths.SpecialInstructions);

        // Catalog references are kept for reporting but restricted so historical orders are never removed.
        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ProductVariant>()
            .WithMany()
            .HasForeignKey(i => i.ProductVariantId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(i => i.OrderItemModifiers)
            .WithOne()
            .HasForeignKey(m => m.OrderItemId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(i => i.OrderItemModifiers).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(i => i.OrderId);
        builder.HasIndex(i => i.ProductId);
        builder.HasIndex(i => i.ProductVariantId);
    }
}
