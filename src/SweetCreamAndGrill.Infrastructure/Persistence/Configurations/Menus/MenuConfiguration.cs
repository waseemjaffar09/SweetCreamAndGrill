using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Menus;
using SweetCreamAndGrill.Domain.Entities.Restaurants;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Menus;

internal sealed class MenuConfiguration : IEntityTypeConfiguration<Menu>
{
    public void Configure(EntityTypeBuilder<Menu> builder)
    {
        builder.ToTable("Menus", Schemas.Menu);
        builder.ConfigureId();
        builder.ConfigureAuditing();

        builder.Property(m => m.Name).IsRequired().HasMaxLength(ColumnLengths.Name);
        builder.Property(m => m.Slug).IsSlug();
        builder.Property(m => m.Description).HasMaxLength(ColumnLengths.Description);

        builder.HasOne<Restaurant>()
            .WithMany()
            .HasForeignKey(m => m.RestaurantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(m => new { m.RestaurantId, m.Slug }).IsUnique();
    }
}
