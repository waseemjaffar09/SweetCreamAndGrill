using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Customization;
using SweetCreamAndGrill.Domain.Entities.Orders;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Orders;

internal sealed class OrderItemModifierConfiguration : IEntityTypeConfiguration<OrderItemModifier>
{
    public void Configure(EntityTypeBuilder<OrderItemModifier> builder)
    {
        builder.ToTable("OrderItemModifiers", Schemas.Orders, t =>
        {
            t.HasCheckConstraint("CK_OrderItemModifiers_Quantity", "[Quantity] > 0");
            t.HasCheckConstraint("CK_OrderItemModifiers_AdditionalPrice", "[AdditionalPrice] >= 0");
        });
        builder.ConfigureId();

        builder.Property(m => m.ModifierGroupName).IsRequired().HasMaxLength(ColumnLengths.Name);
        builder.Property(m => m.ModifierOptionName).IsRequired().HasMaxLength(ColumnLengths.Name);
        builder.Property(m => m.AdditionalPrice).IsMoney();
        builder.Ignore(m => m.LineTotal);

        builder.HasOne<ModifierGroup>()
            .WithMany()
            .HasForeignKey(m => m.ModifierGroupId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ModifierOption>()
            .WithMany()
            .HasForeignKey(m => m.ModifierOptionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(m => m.OrderItemId);
        builder.HasIndex(m => m.ModifierGroupId);
        builder.HasIndex(m => m.ModifierOptionId);
    }
}
