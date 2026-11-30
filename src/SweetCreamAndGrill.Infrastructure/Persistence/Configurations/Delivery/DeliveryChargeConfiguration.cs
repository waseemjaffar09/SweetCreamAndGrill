using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Delivery;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Delivery;

internal sealed class DeliveryChargeConfiguration : IEntityTypeConfiguration<DeliveryCharge>
{
    public void Configure(EntityTypeBuilder<DeliveryCharge> builder)
    {
        builder.ToTable("DeliveryCharges", Schemas.Delivery, t =>
        {
            t.HasCheckConstraint("CK_DeliveryCharges_ChargeAmount", "[ChargeAmount] >= 0");
            t.HasCheckConstraint(
                "CK_DeliveryCharges_FreeDeliveryThreshold",
                "[FreeDeliveryThreshold] IS NULL OR [FreeDeliveryThreshold] >= 0");
        });
        builder.ConfigureId();

        builder.Property(c => c.ChargeAmount).IsMoney();
        builder.Property(c => c.FreeDeliveryThreshold).IsMoney();

        builder.HasOne<DeliveryZone>()
            .WithMany()
            .HasForeignKey(c => c.DeliveryZoneId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(c => c.DeliveryZoneId).IsUnique().HasFilter("[IsActive] = 1");
    }
}
