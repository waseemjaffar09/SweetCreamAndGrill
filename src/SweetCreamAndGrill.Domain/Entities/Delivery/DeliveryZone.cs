using SweetCreamAndGrill.Domain.Common;

namespace SweetCreamAndGrill.Domain.Entities.Delivery;

public sealed class DeliveryZone : AuditableEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private DeliveryZone()
    {
    }
#pragma warning restore CS8618

    public DeliveryZone(
        Guid restaurantId,
        string name,
        decimal minimumOrderAmount,
        int estimatedDeliveryMinutes,
        DateTimeOffset createdAtUtc)
        : base(createdAtUtc)
    {
        RestaurantId = Guard.NotEmpty(restaurantId, "Restaurant");
        Name = Guard.Required(name, "Delivery zone name");
        MinimumOrderAmount = Guard.NotNegativeAmount(minimumOrderAmount, "Minimum order amount");
        EstimatedDeliveryMinutes = Guard.NotNegative(estimatedDeliveryMinutes, "Estimated delivery minutes");
        IsActive = true;
    }

    public Guid RestaurantId { get; private set; }

    public string Name { get; private set; }

    public decimal MinimumOrderAmount { get; private set; }

    public int EstimatedDeliveryMinutes { get; private set; }

    public bool IsActive { get; private set; }

    public void Update(string name, decimal minimumOrderAmount, int estimatedDeliveryMinutes, DateTimeOffset updatedAtUtc)
    {
        Name = Guard.Required(name, "Delivery zone name");
        MinimumOrderAmount = Guard.NotNegativeAmount(minimumOrderAmount, "Minimum order amount");
        EstimatedDeliveryMinutes = Guard.NotNegative(estimatedDeliveryMinutes, "Estimated delivery minutes");
        MarkUpdated(updatedAtUtc);
    }

    public void Activate(DateTimeOffset updatedAtUtc)
    {
        IsActive = true;
        MarkUpdated(updatedAtUtc);
    }

    public void Deactivate(DateTimeOffset updatedAtUtc)
    {
        IsActive = false;
        MarkUpdated(updatedAtUtc);
    }
}
