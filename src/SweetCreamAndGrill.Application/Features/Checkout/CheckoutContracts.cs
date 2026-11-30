using System.ComponentModel.DataAnnotations;
using SweetCreamAndGrill.Application.Features.Cart;
using SweetCreamAndGrill.Application.Features.Orders;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Domain.ValueObjects;

namespace SweetCreamAndGrill.Application.Features.Checkout;

public sealed record Contact([Required,MaxLength(200)] string FirstName,[Required,MaxLength(200)] string LastName,[Required,EmailAddress,MaxLength(254)] string Email,[Required,Phone,StringLength(30,MinimumLength=7)] string PhoneNumber);
public sealed record AddressInput([Required,MaxLength(200)] string AddressLine1,[MaxLength(200)] string? AddressLine2,[Required,MaxLength(100)] string City,[MaxLength(100)] string? County,[Required,MaxLength(32)] string Postcode,[Required,StringLength(2)] string CountryCode);
public sealed record CheckoutInput(Contact? Contact,OrderType OrderType,PaymentMethod PaymentMethod,DateTimeOffset? RequestedFulfillmentAtUtc,AddressInput? DeliveryAddress,Guid? SavedAddressId,[MaxLength(1000)] string? DeliveryInstructions,[MaxLength(2000)] string? CustomerNotes);
public sealed record PlaceInput([Required] CheckoutInput Checkout,[Required,MaxLength(4096)] string CheckoutQuoteId);
public sealed record CheckoutPreview(Guid CartId,string CartVersion,string? CheckoutQuoteId,DateTimeOffset? QuoteExpiresAtUtc,Contact? Contact,OrderType OrderType,DateTimeOffset? RequestedFulfillmentAtUtc,DateTimeOffset? EstimatedFulfillmentAtUtc,Address? DeliveryAddress,LineQuote[] Items,decimal Subtotal,decimal DiscountAmount,decimal? DeliveryCharge,decimal? TotalAmount,string CurrencyCode,DiscountQuote? AppliedPromotion,CartIssue[] ValidationIssues,bool HasPriceChanges,bool CanPlaceOrder);
public sealed record Placement(OrderDetails? Order,bool Replay,CheckoutPreview? UpdatedCheckout,string? ConflictCode,[property:System.Text.Json.Serialization.JsonIgnore] string? GuestSecret,DateTimeOffset? GuestExpires);
public interface ICheckoutService
{
    Task<CheckoutPreview> PreviewAsync(CheckoutInput input,string? guest,CancellationToken ct);
    Task<Placement> PlaceAsync(PlaceInput input,string key,string? guest,CancellationToken ct);
}