using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Customization;
using SweetCreamAndGrill.Domain.Entities.Restaurants;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Customization;

internal sealed class ModifierGroupConfiguration : IEntityTypeConfiguration<ModifierGroup>
{
    public void Configure(EntityTypeBuilder<ModifierGroup> builder)
    {
        builder.ToTable("ModifierGroups", Schemas.Customization, t =>
        {
            t.HasCheckConstraint("CK_ModifierGroups_SelectionType", "[SelectionType] IN (1, 2)");
            t.HasCheckConstraint("CK_ModifierGroups_MinimumSelections", "[MinimumSelections] >= 0");
            t.HasCheckConstraint(
                "CK_ModifierGroups_MaximumSelections",
                "[MaximumSelections] > 0 AND [MaximumSelections] >= [MinimumSelections]");
            t.HasCheckConstraint("CK_ModifierGroups_SingleSelection", "[SelectionType] <> 1 OR [MaximumSelections] = 1");
        });
        builder.ConfigureId();
        builder.ConfigureAuditing();

        builder.Property(g => g.Name).IsRequired().HasMaxLength(ColumnLengths.Name);
        builder.Property(g => g.Description).HasMaxLength(ColumnLengths.Description);
        builder.Ignore(g => g.IsRequired);

        builder.HasOne<Restaurant>()
            .WithMany()
            .HasForeignKey(g => g.RestaurantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(g => new { g.RestaurantId, g.IsActive });
    }
}
