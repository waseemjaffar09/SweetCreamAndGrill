using SweetCreamAndGrill.Domain.Common;
using SweetCreamAndGrill.Domain.ValueObjects;

namespace SweetCreamAndGrill.Domain.Entities.Delivery;

public sealed class DeliveryCharge : BaseEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private DeliveryCharge()
    {
    }
#pragma warning restore CS8618

    public DeliveryCharge(Guid deliveryZoneId, decimal chargeAmount, decimal? freeDeliveryThreshold = null)
    {
        DeliveryZoneId = Guard.NotEmpty(deliveryZoneId, "Delivery zone");
        SetAmounts(chargeAmount, freeDeliveryThreshold);
        IsActive = true;
    }

    public Guid DeliveryZoneId { get; private set; }

    public decimal ChargeAmount { get; private set; }

    public decimal? FreeDeliveryThreshold { get; private set; }

    public bool IsActive { get; private set; }

    public void Update(decimal chargeAmount, decimal? freeDeliveryThreshold) =>
        SetAmounts(chargeAmount, freeDeliveryThreshold);

    /// <summary>
    /// Calculates the delivery charge for an order subtotal, applying the free-delivery threshold when configured.
    /// </summary>
    public decimal CalculateCharge(decimal orderSubtotal)
    {
        Guard.NotNegativeAmount(orderSubtotal, "Order subtotal");

        return FreeDeliveryThreshold is { } threshold && Money.Round(orderSubtotal) >= threshold
            ? 0m
            : ChargeAmount;
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    private void SetAmounts(decimal chargeAmount, decimal? freeDeliveryThreshold)
    {
        ChargeAmount = Guard.NotNegativeAmount(chargeAmount, "Delivery charge");
        FreeDeliveryThreshold = freeDeliveryThreshold is { } threshold
            ? Guard.NotNegativeAmount(threshold, "Free delivery threshold")
            : null;
    }
}
