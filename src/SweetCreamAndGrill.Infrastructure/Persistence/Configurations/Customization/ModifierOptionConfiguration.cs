using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Customization;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Customization;

internal sealed class ModifierOptionConfiguration : IEntityTypeConfiguration<ModifierOption>
{
    public void Configure(EntityTypeBuilder<ModifierOption> builder)
    {
        builder.ToTable("ModifierOptions", Schemas.Customization, t =>
            t.HasCheckConstraint("CK_ModifierOptions_AdditionalPrice", "[AdditionalPrice] >= 0"));
        builder.ConfigureId();
        builder.ConfigureAuditing();

        builder.Property(o => o.Name).IsRequired().HasMaxLength(ColumnLengths.Name);
        builder.Property(o => o.Description).HasMaxLength(ColumnLengths.Description);
        builder.Property(o => o.AdditionalPrice).IsMoney();

        // Options are referenced by historical order modifiers; deleting a group must not silently remove them.
        builder.HasOne<ModifierGroup>()
            .WithMany()
            .HasForeignKey(o => o.ModifierGroupId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(o => new { o.ModifierGroupId, o.DisplayOrder });
    }
}
