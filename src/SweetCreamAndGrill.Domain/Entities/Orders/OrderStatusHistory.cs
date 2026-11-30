using SweetCreamAndGrill.Domain.Common;
using SweetCreamAndGrill.Domain.Enums;

namespace SweetCreamAndGrill.Domain.Entities.Orders;

/// <summary>
/// Audit record of an order status change. Created only by the <see cref="Order"/> aggregate.
/// </summary>
public sealed class OrderStatusHistory : BaseEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private OrderStatusHistory()
    {
    }
#pragma warning restore CS8618

    internal OrderStatusHistory(
        Guid orderId,
        OrderStatus? previousStatus,
        OrderStatus newStatus,
        DateTimeOffset changedAtUtc,
        string? changedBy,
        string? notes)
    {
        OrderId = orderId;
        PreviousStatus = previousStatus;
        NewStatus = newStatus;
        ChangedAtUtc = Guard.Utc(changedAtUtc, "Status change timestamp");
        ChangedBy = Guard.Optional(changedBy);
        Notes = Guard.Optional(notes);
    }

    public Guid OrderId { get; private set; }

    public OrderStatus? PreviousStatus { get; private set; }

    public OrderStatus NewStatus { get; private set; }

    public DateTimeOffset ChangedAtUtc { get; private set; }

    public string? ChangedBy { get; private set; }

    public string? Notes { get; private set; }
}
