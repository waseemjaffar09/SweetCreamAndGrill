using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Restaurants;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Restaurants;

internal sealed class SpecialOpeningHourConfiguration : IEntityTypeConfiguration<SpecialOpeningHour>
{
    public void Configure(EntityTypeBuilder<SpecialOpeningHour> builder)
    {
        builder.ToTable("SpecialOpeningHours", Schemas.Restaurant, t =>
            t.HasCheckConstraint(
                "CK_SpecialOpeningHours_Times",
                "[IsClosed] = 1 OR ([OpeningTime] IS NOT NULL AND [ClosingTime] IS NOT NULL AND [OpeningTime] <> [ClosingTime])"));
        builder.ConfigureId();

        builder.Property(h => h.Date).HasColumnType("date");
        builder.Property(h => h.OpeningTime).HasColumnType("time(0)");
        builder.Property(h => h.ClosingTime).HasColumnType("time(0)");
        builder.Property(h => h.Description).HasMaxLength(ColumnLengths.ShortText);

        builder.HasOne<Restaurant>()
            .WithMany()
            .HasForeignKey(h => h.RestaurantId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(h => new { h.RestaurantId, h.Date });
    }
}
