using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Restaurants;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Restaurants;

internal sealed class RestaurantSettingsConfiguration : IEntityTypeConfiguration<RestaurantSettings>
{
    public void Configure(EntityTypeBuilder<RestaurantSettings> builder)
    {
        builder.ToTable("RestaurantSettings", Schemas.Restaurant, t =>
        {
            t.HasCheckConstraint("CK_RestaurantSettings_MinimumOrderAmount", "[MinimumOrderAmount] >= 0");
            t.HasCheckConstraint("CK_RestaurantSettings_EstimatedPreparationMinutes", "[EstimatedPreparationMinutes] >= 0");
            t.HasCheckConstraint("CK_RestaurantSettings_MaximumScheduledOrderDays", "[MaximumScheduledOrderDays] >= 0");
        });
        builder.ConfigureId();
        builder.ConfigureAuditing();
        builder.ConfigureRowVersion();

        builder.Property(s => s.CurrencyCode).IsCurrencyCode();
        builder.Property(s => s.TimeZoneId).IsRequired().HasMaxLength(ColumnLengths.TimeZoneId).IsUnicode(false);
        builder.Property(s => s.MinimumOrderAmount).IsMoney();
        builder.Property(s => s.TemporaryClosureMessage).HasMaxLength(ColumnLengths.ShortText);

        builder.HasOne<Restaurant>()
            .WithOne()
            .HasForeignKey<RestaurantSettings>(s => s.RestaurantId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(s => s.RestaurantId).IsUnique();
    }
}
