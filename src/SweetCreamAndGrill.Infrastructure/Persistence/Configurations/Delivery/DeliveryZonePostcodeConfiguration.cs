using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Delivery;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Delivery;

internal sealed class DeliveryZonePostcodeConfiguration : IEntityTypeConfiguration<DeliveryZonePostcode>
{
    public void Configure(EntityTypeBuilder<DeliveryZonePostcode> builder)
    {
        builder.ToTable("DeliveryZonePostcodes", Schemas.Delivery);
        builder.ConfigureId();

        builder.Property(p => p.PostcodePattern).IsRequired().HasMaxLength(ColumnLengths.Postcode).IsUnicode(false);

        builder.HasOne<DeliveryZone>()
            .WithMany()
            .HasForeignKey(p => p.DeliveryZoneId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(p => new { p.DeliveryZoneId, p.PostcodePattern }).IsUnique();
    }
}
