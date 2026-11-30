using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Menus;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Menus;

internal sealed class ProductImageConfiguration : IEntityTypeConfiguration<ProductImage>
{
    public void Configure(EntityTypeBuilder<ProductImage> builder)
    {
        builder.ToTable("ProductImages", Schemas.Menu);
        builder.ConfigureId();

        builder.Property(i => i.ImageUrl).IsRequired().HasMaxLength(ColumnLengths.Url);
        builder.Property(i => i.AltText).HasMaxLength(ColumnLengths.ShortText);

        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(i => new { i.ProductId, i.DisplayOrder });
    }
}
