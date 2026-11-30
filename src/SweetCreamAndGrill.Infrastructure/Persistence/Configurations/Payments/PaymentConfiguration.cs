using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Orders;
using SweetCreamAndGrill.Domain.Entities.Payments;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Payments;

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments", Schemas.Payments, t =>
        {
            t.HasCheckConstraint("CK_Payments_Amount", "[Amount] >= 0");
            t.HasCheckConstraint("CK_Payments_PaymentMethod", "[PaymentMethod] IN (1, 2)");
            t.HasCheckConstraint("CK_Payments_PaymentStatus", "[PaymentStatus] BETWEEN 1 AND 7");
        });
        builder.ConfigureId();
        builder.ConfigureAuditing();
        builder.ConfigureRowVersion();

        builder.Property(p => p.Amount).IsMoney();
        builder.Property(p => p.CurrencyCode).IsCurrencyCode();
        builder.Property(p => p.Provider).HasMaxLength(ColumnLengths.Label).IsUnicode(false);
        builder.Property(p => p.ProviderPaymentId).HasMaxLength(ColumnLengths.ProviderIdentifier).IsUnicode(false);
        builder.Property(p => p.FailureReason).HasMaxLength(ColumnLengths.ShortText);

        builder.Ignore(p => p.IsCaptured);
        builder.Property(p => p.ReconciliationIssue).HasMaxLength(100);
        builder.HasIndex(p => p.ExpiresAtUtc).HasFilter("[ExpiresAtUtc] IS NOT NULL");
        builder.Ignore(p => p.RefundedAmount);
        builder.Ignore(p => p.RefundableAmount);

        // Payment history is never removed together with an order.
        builder.HasOne<Order>()
            .WithMany()
            .HasForeignKey(p => p.OrderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.Refunds)
            .WithOne()
            .HasForeignKey(r => r.PaymentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(p => p.Refunds).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(p => new { p.OrderId, p.PaymentStatus });
        builder.HasIndex(p => new { p.Provider, p.ProviderPaymentId })
            .IsUnique()
            .HasFilter("[Provider] IS NOT NULL AND [ProviderPaymentId] IS NOT NULL");
    }
}
