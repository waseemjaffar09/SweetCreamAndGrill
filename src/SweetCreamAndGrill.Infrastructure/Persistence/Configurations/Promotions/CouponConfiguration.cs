using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Promotions;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Promotions;

internal sealed class CouponConfiguration : IEntityTypeConfiguration<Coupon>
{
    public void Configure(EntityTypeBuilder<Coupon> builder)
    {
        builder.ToTable("Coupons", Schemas.Promotions, t =>
        {
            t.HasCheckConstraint("CK_Coupons_UsageCount", "[UsageCount] >= 0");
            t.HasCheckConstraint(
                "CK_Coupons_MaximumUsageCount",
                "[ReservedCount] >= 0 AND ([MaximumUsageCount] IS NULL OR ([MaximumUsageCount] > 0 AND CAST([UsageCount] AS bigint) + [ReservedCount] <= [MaximumUsageCount]))");
        });
        builder.ConfigureId();
        builder.ConfigureAuditing();
        builder.ConfigureRowVersion();

        // Codes are stored normalised (trimmed, upper case) by the domain.
        builder.Property(c => c.Code).IsRequired().HasMaxLength(ColumnLengths.CouponCode);
        builder.Ignore(c => c.HasRemainingUses);

        builder.HasOne<Offer>()
            .WithMany()
            .HasForeignKey(c => c.OfferId)
            .OnDelete(DeleteBehavior.Restrict);

        // Single-location: coupon codes are globally unique (see DATABASE.md for multi-location notes).
        builder.HasIndex(c => c.Code).IsUnique();
        builder.HasIndex(c => c.OfferId);
    }
}
