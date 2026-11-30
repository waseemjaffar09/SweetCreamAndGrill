using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Menus;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Menus;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products", Schemas.Menu, t =>
            t.HasCheckConstraint("CK_Products_BasePrice", "[BasePrice] >= 0"));
        builder.ConfigureId();
        builder.ConfigureAuditing();
        builder.ConfigureRowVersion();

        builder.Property(p => p.Name).IsRequired().HasMaxLength(ColumnLengths.Name);
        builder.Property(p => p.Slug).IsSlug();
        builder.Property(p => p.Description).HasMaxLength(ColumnLengths.Description);
        builder.Property(p => p.BasePrice).IsMoney();

        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => new { p.CategoryId, p.Slug }).IsUnique();
        builder.HasIndex(p => new { p.CategoryId, p.IsActive, p.IsAvailable });
        builder.HasIndex(p => new { p.IsFeatured, p.IsAvailable });
    }
}
