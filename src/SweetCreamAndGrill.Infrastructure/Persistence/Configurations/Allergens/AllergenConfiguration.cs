using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Allergens;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Allergens;

internal sealed class AllergenConfiguration : IEntityTypeConfiguration<Allergen>
{
    public void Configure(EntityTypeBuilder<Allergen> builder)
    {
        builder.ToTable("Allergens", Schemas.Allergens);
        builder.ConfigureId();

        builder.Property(a => a.Name).IsRequired().HasMaxLength(ColumnLengths.Name);
        builder.Property(a => a.Code).IsRequired().HasMaxLength(ColumnLengths.AllergenCode).IsUnicode(false);
        builder.Property(a => a.Description).HasMaxLength(ColumnLengths.Description);

        builder.HasIndex(a => a.Code).IsUnique();
    }
}
