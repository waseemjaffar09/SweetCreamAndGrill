using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SweetCreamAndGrill.Infrastructure.Payments;

internal sealed class StripeEventReceipt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string EventId { get; init; }
    public required string EventType { get; init; }
    public DateTimeOffset ReceivedAtUtc { get; init; }
    public Guid? PaymentId { get; init; }
}
internal sealed class EventMapping : IEntityTypeConfiguration<StripeEventReceipt>
{
    public void Configure(EntityTypeBuilder<StripeEventReceipt> b) { b.ToTable("StripeWebhookEvents","payments"); b.HasKey(e => e.Id); b.Property(e => e.EventId).HasMaxLength(255).IsUnicode(false); b.Property(e => e.EventType).HasMaxLength(100); b.HasIndex(e => e.EventId).IsUnique(); }
}