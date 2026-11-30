using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Promotions;
using SweetCreamAndGrill.Domain.Entities.Restaurants;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Promotions;

internal sealed class OfferConfiguration : IEntityTypeConfiguration<Offer>
{
    public void Configure(EntityTypeBuilder<Offer> builder)
    {
        builder.ToTable("Offers", Schemas.Promotions, t =>
        {
            t.HasCheckConstraint("CK_Offers_OfferType", "[OfferType] IN (1, 2)");
            t.HasCheckConstraint("CK_Offers_DiscountType", "[DiscountType] IN (1, 2)");
            t.HasCheckConstraint(
                "CK_Offers_DiscountValue",
                "([DiscountType] = 1 AND [DiscountValue] BETWEEN 0 AND 100) OR ([DiscountType] = 2 AND [DiscountValue] >= 0)");
            t.HasCheckConstraint("CK_Offers_MinimumOrderAmount", "[MinimumOrderAmount] >= 0");
            t.HasCheckConstraint("CK_Offers_Schedule", "[EndsAtUtc] IS NULL OR [EndsAtUtc] >= [StartsAtUtc]");
        });
        builder.ConfigureId();
        builder.ConfigureAuditing();

        builder.Property(o => o.Name).IsRequired().HasMaxLength(ColumnLengths.Name);
        builder.Property(o => o.Description).HasMaxLength(ColumnLengths.Description);

        // Holds either a percentage (unrounded, up to 4 dp) or a fixed amount (rounded to 2 dp by the domain).
        builder.Property(o => o.DiscountValue).HasPrecision(18, 4);
        builder.Property(o => o.MinimumOrderAmount).IsMoney();

        builder.HasOne<Restaurant>()
            .WithMany()
            .HasForeignKey(o => o.RestaurantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(o => new { o.RestaurantId, o.IsActive, o.StartsAtUtc });
    }
}
