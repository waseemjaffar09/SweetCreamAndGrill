using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Allergens;
using SweetCreamAndGrill.Domain.Entities.Menus;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Allergens;

internal sealed class ProductAllergenConfiguration : IEntityTypeConfiguration<ProductAllergen>
{
    public void Configure(EntityTypeBuilder<ProductAllergen> builder)
    {
        builder.ToTable("ProductAllergens", Schemas.Allergens);
        builder.ConfigureId();

        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(a => a.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Allergen>()
            .WithMany()
            .HasForeignKey(a => a.AllergenId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => new { a.ProductId, a.AllergenId }).IsUnique();
        builder.HasIndex(a => a.AllergenId);
    }
}
