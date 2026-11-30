using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Menus;
using SweetCreamAndGrill.Domain.Entities.Promotions;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Promotions;

internal sealed class OfferProductConfiguration : IEntityTypeConfiguration<OfferProduct>
{
    public void Configure(EntityTypeBuilder<OfferProduct> builder)
    {
        builder.ToTable("OfferProducts", Schemas.Promotions);
        builder.ConfigureId();

        builder.HasOne<Offer>()
            .WithMany()
            .HasForeignKey(p => p.OfferId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(p => p.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(p => new { p.OfferId, p.ProductId }).IsUnique();
        builder.HasIndex(p => p.ProductId);
    }
}
