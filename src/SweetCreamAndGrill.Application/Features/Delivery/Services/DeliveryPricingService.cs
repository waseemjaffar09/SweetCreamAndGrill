using System.Security.Cryptography;
using System.Text.Json;
using SweetCreamAndGrill.Application.Features.Cart;
using SweetCreamAndGrill.Domain.Enums;

namespace SweetCreamAndGrill.Application.Features.Delivery;

public static class DeliveryPricingService
{
    private static string Digest(object value) => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value)));

    public static CartResponse Apply(CartResponse food, DeliveryContext context,string? acknowledged)
    {
        var coverage = context.Coverage;
        var issues = food.ValidationIssues.Concat(context.Issues).ToList();
        var remaining = Math.Max(0,coverage.MinimumOrderAmount-food.Subtotal);
        if (remaining > 0) issues.Add(new("Delivery","MinimumOrderNotMet","Add more food to meet the delivery minimum."));
        decimal? charge = context.Zone.Reason == "Available" && !food.HasInvalidItems && food.Items.All(l => l.Pricing != null) ? context.Zone.Charge?.CalculateCharge(food.Subtotal) : null;
        var threshold = coverage.FreeDeliveryThreshold;
        bool free = charge.HasValue && threshold.HasValue && food.Subtotal >= threshold.Value;
        var signature = charge == null ? null : Digest(new { context.Zone.ZoneId,coverage.NormalizedPostcode,context.Requested,coverage.ConfiguredDeliveryCharge,coverage.EstimatedDeliveryMinutes,coverage.MinimumOrderAmount,threshold,charge,free });
        if (signature != null && signature != acknowledged) issues.Add(new("Pricing","DeliveryPriceChanged","Review and accept the current delivery quote."));
        return food with { OrderType = OrderType.Delivery,RequestedFulfillmentAtUtc=context.Requested,DeliveryPostcode=coverage.NormalizedPostcode,DeliveryCoverage=coverage,
            DeliverySignature=signature,DeliveryCharge=charge,Total=food.DiscountedFoodSubtotal+charge,IsFreeDeliveryApplied=free,
            RemainingAmountForFreeDelivery=threshold.HasValue && charge.HasValue ? Math.Max(0,threshold.Value-food.Subtotal) : null,
            EstimatedDeliveryAtUtc=coverage.IsDeliveryCurrentlyAvailable && coverage.EstimatedDeliveryMinutes is {} minutes ? context.Requested ?? context.Now.AddMinutes(minutes) : null,
            MinimumOrderAmount=coverage.MinimumOrderAmount,RemainingMinimumOrderAmount=remaining,ValidationIssues=issues.ToArray(),HasPriceChanges=issues.Any(i => i.Category == "Pricing"),
            CanProceedToCheckout=issues.Count == 0 && charge.HasValue,QuoteId=Digest(new {food.QuoteId,signature,coverage.NormalizedPostcode,context.Requested,food.DiscountedFoodSubtotal,charge}) };
    }
}