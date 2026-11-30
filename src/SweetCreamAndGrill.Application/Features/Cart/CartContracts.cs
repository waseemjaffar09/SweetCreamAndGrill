using System.ComponentModel.DataAnnotations;
using SweetCreamAndGrill.Application.Features.Modifiers;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Domain.Entities.Cart;

namespace SweetCreamAndGrill.Application.Features.Cart;

public sealed record CartLimits(int GuestDays,int CustomerDays,int LineQuantity,int Lines,int TotalQuantity);
public sealed record ItemInput(Guid ProductId,Guid? ProductVariantId,int Quantity,[Required,MaxLength(500)] Selection[] SelectedModifierGroups,[MaxLength(1000)] string? SpecialInstructions);
public sealed record FulfillmentInput(OrderType OrderType,DateTimeOffset? RequestedFulfillmentAtUtc,[MaxLength(32)] string? DeliveryPostcode = null);
public sealed record CartIssue(string Category,string Code,string Message,Guid? CartItemId = null);
public sealed record LineQuote(Guid CartItemId,Guid ProductId,Guid? ProductVariantId,string? ProductName,string? ProductImageUrl,int Quantity,string? SpecialInstructions,Selection[] Selections,Preview? Pricing,string AvailabilityStatus,decimal PreviousUnitPrice,decimal PreviousModifierTotal,bool HasPriceChanged)
{
    public decimal PreviousLineTotal => PreviousUnitPrice * Quantity;
    public decimal? PriceDifference => Pricing?.LineTotal - PreviousLineTotal;
}
public sealed record DiscountQuote(Guid OfferId,string Name,decimal Amount);
public sealed record CartResponse(Guid CartId,string CurrencyCode,OrderType? OrderType,DateTimeOffset? RequestedFulfillmentAtUtc,LineQuote[] Items,int TotalItemCount,decimal Subtotal,decimal DiscountTotal,decimal DiscountedFoodSubtotal,decimal? DeliveryCharge,decimal? Total,DiscountQuote? AppliedOffer,string? AppliedCoupon,decimal MinimumOrderAmount,decimal RemainingMinimumOrderAmount,bool HasPriceChanges,bool HasInvalidItems,bool CanProceedToCheckout,CartIssue[] ValidationIssues,DateTimeOffset ExpiresAtUtc,string ConcurrencyVersion,string QuoteId)
{
    public bool IsDeliveryChargeCalculated => DeliveryCharge.HasValue;
    public bool IsMinimumOrderMet => RemainingMinimumOrderAmount == 0;
    public decimal CurrentQualifyingSubtotal => Subtotal;
    public string? DeliveryPostcode { get; init; }
    [System.Text.Json.Serialization.JsonIgnore] public Delivery.CoverageResponse? DeliveryCoverage { get; init; }
    [System.Text.Json.Serialization.JsonIgnore] public string? DeliverySignature { get; init; }
    public string? NormalizedPostcode => DeliveryPostcode;
    public decimal FoodSubtotal => Subtotal;
    public bool? IsDeliveryPostcodeValid => DeliveryCoverage?.IsValidPostcodeFormat;
    public bool? IsWithinDeliveryArea => DeliveryCoverage?.IsWithinDeliveryArea;
    public bool? IsDeliveryAvailable => DeliveryCoverage?.IsDeliveryCurrentlyAvailable;
    public decimal? FreeDeliveryThreshold => DeliveryCoverage?.FreeDeliveryThreshold;
    public int? EstimatedDeliveryMinutes => DeliveryCoverage?.EstimatedDeliveryMinutes;
    public decimal? RemainingAmountForFreeDelivery { get; init; }
    public bool IsFreeDeliveryApplied { get; init; }
    public DateTimeOffset? EstimatedDeliveryAtUtc { get; init; }
}
public enum CartAction { Get,Create,Add,Update,Quantity,Remove,Clear,Fulfillment,Coupon,RemoveCoupon,Validate,Accept,Merge,DeliveryQuote }
public sealed record CartCommand(CartAction Action,Guid? ItemId = null,ItemInput? Input = null,int? Quantity = null,FulfillmentInput? Fulfillment = null,string? Coupon = null,string? QuoteId = null);
public sealed class CartResult(CartResponse response,string? cookie,bool clear)
{
    public CartResponse Response { get; } = response;
    [System.Text.Json.Serialization.JsonIgnore] public string? Cookie { get; } = cookie;
    public bool ClearCookie { get; } = clear;
}
public interface ICartService { Task<CartResult> ExecuteAsync(CartCommand command,string? guestToken,string? version,CancellationToken ct); }
public interface ICartCatalogue { Task<Dictionary<Guid,ProductDetails>> CartProducts(Guid[] ids,DateTimeOffset? time,OrderType? method,CancellationToken ct); }