using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Customization;
using SweetCreamAndGrill.Domain.Entities.Menus;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Customization;

internal sealed class ProductModifierGroupConfiguration : IEntityTypeConfiguration<ProductModifierGroup>
{
    public void Configure(EntityTypeBuilder<ProductModifierGroup> builder)
    {
        builder.ToTable("ProductModifierGroups", Schemas.Customization, t =>
        {
            t.HasCheckConstraint(
                "CK_ProductModifierGroups_MinimumOverride",
                "[MinimumSelectionsOverride] IS NULL OR [MinimumSelectionsOverride] >= 0");
            t.HasCheckConstraint(
                "CK_ProductModifierGroups_MaximumOverride",
                "[MaximumSelectionsOverride] IS NULL OR [MaximumSelectionsOverride] > 0");
            t.HasCheckConstraint(
                "CK_ProductModifierGroups_OverrideRange",
                "[MinimumSelectionsOverride] IS NULL OR [MaximumSelectionsOverride] IS NULL OR [MaximumSelectionsOverride] >= [MinimumSelectionsOverride]");
        });
        builder.ConfigureId();

        // Removing a product removes its assignments; a modifier group in use cannot be deleted.
        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(p => p.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<ModifierGroup>()
            .WithMany()
            .HasForeignKey(p => p.ModifierGroupId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => new { p.ProductId, p.ModifierGroupId }).IsUnique();
        builder.HasIndex(p => p.ModifierGroupId);
    }
}
