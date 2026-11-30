using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Orders;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Orders;

internal sealed class OrderStatusHistoryConfiguration : IEntityTypeConfiguration<OrderStatusHistory>
{
    public void Configure(EntityTypeBuilder<OrderStatusHistory> builder)
    {
        builder.ToTable("OrderStatusHistory", Schemas.Orders, t =>
        {
            t.HasCheckConstraint("CK_OrderStatusHistory_NewStatus", "[NewStatus] BETWEEN 1 AND 10");
            t.HasCheckConstraint(
                "CK_OrderStatusHistory_PreviousStatus",
                "[PreviousStatus] IS NULL OR [PreviousStatus] BETWEEN 1 AND 10");
        });
        builder.ConfigureId();

        builder.Property(h => h.ChangedAtUtc).IsRequired();
        builder.Property(h => h.ChangedBy).HasMaxLength(ColumnLengths.ChangedBy);
        builder.Property(h => h.Notes).HasMaxLength(ColumnLengths.Notes);

        builder.HasIndex(h => new { h.OrderId, h.ChangedAtUtc });
    }
}
