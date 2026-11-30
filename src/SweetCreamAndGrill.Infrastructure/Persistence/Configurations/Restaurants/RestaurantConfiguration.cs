using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Restaurants;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Restaurants;

internal sealed class RestaurantConfiguration : IEntityTypeConfiguration<Restaurant>
{
    public void Configure(EntityTypeBuilder<Restaurant> builder)
    {
        builder.ToTable("Restaurants", Schemas.Restaurant);
        builder.ConfigureId();
        builder.ConfigureAuditing();

        builder.Property(r => r.Name).IsRequired().HasMaxLength(ColumnLengths.Name);
        builder.Property(r => r.Slug).IsSlug();
        builder.Property(r => r.Description).HasMaxLength(ColumnLengths.Description);
        builder.Property(r => r.Email).HasMaxLength(ColumnLengths.Email);
        builder.Property(r => r.PhoneNumber).HasMaxLength(ColumnLengths.PhoneNumber);
        builder.Property(r => r.LogoUrl).HasMaxLength(ColumnLengths.Url);
        builder.Property(r => r.BannerImageUrl).HasMaxLength(ColumnLengths.Url);
        builder.Property(r => r.IsActive).IsRequired();

        builder.ComplexProperty(r => r.Address, a => a.ConfigureAddress());

        builder.HasIndex(r => r.Slug).IsUnique();
    }
}
