using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Payments;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Payments;

internal sealed class RefundConfiguration : IEntityTypeConfiguration<Refund>
{
    public void Configure(EntityTypeBuilder<Refund> builder)
    {
        builder.ToTable("Refunds", Schemas.Payments, t =>
        {
            t.HasCheckConstraint("CK_Refunds_Amount", "[Amount] > 0");
            t.HasCheckConstraint("CK_Refunds_RefundStatus", "[RefundStatus] BETWEEN 1 AND 5");
        });
        builder.ConfigureId();

        builder.Property(r => r.Amount).IsMoney();
        builder.Property(r => r.ProviderRefundId).HasMaxLength(ColumnLengths.ProviderIdentifier).IsUnicode(false);
        builder.Property(r => r.Reason).HasMaxLength(ColumnLengths.ShortText);
        builder.Property(r => r.CreatedAtUtc).IsRequired();

        builder.HasIndex(r => r.PaymentId);
        builder.Property(r => r.KeyHash).HasMaxLength(64).IsUnicode(false);
        builder.HasIndex(r => new { r.PaymentId,r.KeyHash }).IsUnique().HasFilter("[KeyHash] IS NOT NULL");
        builder.HasIndex(r => r.ProviderRefundId)
            .IsUnique()
            .HasFilter("[ProviderRefundId] IS NOT NULL");
    }
}
