using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Allergens;
using SweetCreamAndGrill.Domain.Entities.Customization;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Allergens;

internal sealed class ModifierOptionAllergenConfiguration : IEntityTypeConfiguration<ModifierOptionAllergen>
{
    public void Configure(EntityTypeBuilder<ModifierOptionAllergen> builder)
    {
        builder.ToTable("ModifierOptionAllergens", Schemas.Allergens);
        builder.ConfigureId();

        builder.HasOne<ModifierOption>()
            .WithMany()
            .HasForeignKey(a => a.ModifierOptionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Allergen>()
            .WithMany()
            .HasForeignKey(a => a.AllergenId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => new { a.ModifierOptionId, a.AllergenId }).IsUnique();
        builder.HasIndex(a => a.AllergenId);
    }
}
