using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Delivery;
using SweetCreamAndGrill.Domain.Entities.Restaurants;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Delivery;

internal sealed class DeliveryZoneConfiguration : IEntityTypeConfiguration<DeliveryZone>
{
    public void Configure(EntityTypeBuilder<DeliveryZone> builder)
    {
        builder.ToTable("DeliveryZones", Schemas.Delivery, t =>
        {
            t.HasCheckConstraint("CK_DeliveryZones_MinimumOrderAmount", "[MinimumOrderAmount] >= 0");
            t.HasCheckConstraint("CK_DeliveryZones_EstimatedDeliveryMinutes", "[EstimatedDeliveryMinutes] >= 0");
        });
        builder.ConfigureId();
        builder.ConfigureAuditing();

        builder.Property(z => z.Name).IsRequired().HasMaxLength(ColumnLengths.Name);
        builder.Property(z => z.MinimumOrderAmount).IsMoney();

        builder.HasOne<Restaurant>()
            .WithMany()
            .HasForeignKey(z => z.RestaurantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(z => new { z.RestaurantId, z.IsActive });
    }
}
