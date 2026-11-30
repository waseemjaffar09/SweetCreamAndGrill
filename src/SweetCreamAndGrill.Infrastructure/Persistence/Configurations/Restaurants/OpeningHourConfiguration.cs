using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Restaurants;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Restaurants;

internal sealed class OpeningHourConfiguration : IEntityTypeConfiguration<OpeningHour>
{
    public void Configure(EntityTypeBuilder<OpeningHour> builder)
    {
        builder.ToTable("OpeningHours", Schemas.Restaurant, t =>
        {
            t.HasCheckConstraint("CK_OpeningHours_DayOfWeek", "[DayOfWeek] BETWEEN 0 AND 6");
            t.HasCheckConstraint(
                "CK_OpeningHours_Times",
                "[IsClosed] = 1 OR ([OpeningTime] IS NOT NULL AND [ClosingTime] IS NOT NULL AND [OpeningTime] <> [ClosingTime])");
        });
        builder.ConfigureId();

        // Restaurant-local times (not UTC); closing before opening means the interval ends next day.
        builder.Property(h => h.OpeningTime).HasColumnType("time(0)");
        builder.Property(h => h.ClosingTime).HasColumnType("time(0)");

        builder.HasOne<Restaurant>()
            .WithMany()
            .HasForeignKey(h => h.RestaurantId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(h => new { h.RestaurantId, h.DayOfWeek });
    }
}
