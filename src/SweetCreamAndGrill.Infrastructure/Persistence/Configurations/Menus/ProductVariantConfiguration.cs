using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Menus;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Menus;

internal sealed class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
{
    public void Configure(EntityTypeBuilder<ProductVariant> builder)
    {
        builder.ToTable("ProductVariants", Schemas.Menu, t =>
            t.HasCheckConstraint("CK_ProductVariants_Price", "[Price] >= 0"));
        builder.ConfigureId();
        builder.ConfigureRowVersion();

        builder.Property(v => v.Name).IsRequired().HasMaxLength(ColumnLengths.Name);
        builder.Property(v => v.Description).HasMaxLength(ColumnLengths.Description);
        builder.Property(v => v.Price).IsMoney();
        builder.Property(v => v.Sku).HasMaxLength(ColumnLengths.Sku).IsUnicode(false);

        // Variants are referenced by order items, so a product with ordered variants cannot be hard-deleted.
        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(v => v.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(v => new { v.ProductId, v.IsAvailable });
    }
}
