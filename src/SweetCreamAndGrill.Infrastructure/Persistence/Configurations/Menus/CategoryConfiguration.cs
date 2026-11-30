using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Menus;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Menus;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories", Schemas.Menu, t =>
            t.HasCheckConstraint("CK_Categories_NotSelfParent", "[ParentCategoryId] IS NULL OR [ParentCategoryId] <> [Id]"));
        builder.ConfigureId();
        builder.ConfigureAuditing();

        builder.Property(c => c.Name).IsRequired().HasMaxLength(ColumnLengths.Name);
        builder.Property(c => c.Slug).IsSlug();
        builder.Property(c => c.Description).HasMaxLength(ColumnLengths.Description);
        builder.Property(c => c.ImageUrl).HasMaxLength(ColumnLengths.Url);

        builder.HasOne<Menu>()
            .WithMany()
            .HasForeignKey(c => c.MenuId)
            .OnDelete(DeleteBehavior.Restrict);

        // Self-reference must not cascade (SQL Server rejects cyclic cascade paths).
        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(c => c.ParentCategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // Category slugs are unique within a menu (route: /{menu}/{category}).
        builder.HasIndex(c => new { c.MenuId, c.Slug }).IsUnique();
        builder.HasIndex(c => new { c.MenuId, c.ParentCategoryId, c.DisplayOrder });
        builder.HasIndex(c => c.ParentCategoryId);
    }
}
