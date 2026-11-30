using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Authentication;
using SweetCreamAndGrill.Application.Features.Cart;
using SweetCreamAndGrill.Application.Features.Checkout;
using SweetCreamAndGrill.Application.Features.Delivery;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Application.Features.Orders;
using SweetCreamAndGrill.Application.Features.Restaurant.Services;
using SweetCreamAndGrill.Domain.Entities.Customers;
using SweetCreamAndGrill.Domain.Entities.Orders;
using SweetCreamAndGrill.Domain.Entities.Payments;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Domain.ValueObjects;
using Basket = SweetCreamAndGrill.Domain.Entities.Cart.Cart;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Checkout;

internal sealed partial class CheckoutService(ApplicationDbContext db,BasketService baskets,IRestaurantRepository restaurant,ICurrentUserService user,ICartCatalogue catalogue,CartPricingService pricing,DeliveryEligibilityService delivery,RestaurantAvailabilityService availability,IDataProtectionProvider protection,IConfiguration config,TimeProvider clock,ILogger<CheckoutService> log,CustomerOrders orders,Infrastructure.Payments.StripeSettings stripe) : ICheckoutService
{
    private readonly IDataProtector tokens = protection.CreateProtector("SCG.Checkout.Quote.v1");
    private sealed record Ticket(Guid Restaurant,Guid Cart,string Version,string Owner,string Terms,DateTimeOffset Issued,DateTimeOffset Expires);
    private sealed record Evaluation(CheckoutPreview Preview,Ticket Ticket,Guid? Zone,PromotionSnapshot Promotions,string? Instructions);
    private static string Hash(object value) => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value)));
    private async Task<Customer?> CustomerAsync(CancellationToken ct) => !user.IsAuthenticated ? null : await db.Customers.AsNoTracking().SingleOrDefaultAsync(c => c.IsActive && user.UserId != null && c.IdentityUserId == user.UserId,ct) ?? throw new ConflictException("SignInRequired: an active customer profile is required.");
    private static string Owner(Customer? c,string? guest) => c?.Id.ToString("N") ?? BasketService.GuestHash(guest) ?? throw new NotFoundException("Cart","current");
    private async Task<Basket> Current(Guid r,Customer? customer,string owner,CancellationToken ct)
    {
        var q = baskets.Active(r);
        return (customer == null ? await q.SingleOrDefaultAsync(c => c.CustomerId == null && c.GuestTokenHash == owner,ct) : await q.SingleOrDefaultAsync(c => c.CustomerId == customer.Id,ct)) ?? throw new NotFoundException("Cart","current");
    }
    private async Task<Evaluation> Evaluate(CheckoutInput x,RestaurantState state,Customer? customer,string owner,Basket cart,CancellationToken ct)
    {
        var now = clock.GetUtcNow(); var requested = x.RequestedFulfillmentAtUtc?.ToUniversalTime();
        var issues = new List<CartIssue>();
        void Flag(string code,string message) => issues.Add(new("Checkout",code,message));
        var contact = x.Contact ?? (customer == null ? null : new Contact(customer.FirstName,customer.LastName,customer.Email,customer.PhoneNumber ?? ""));
        if (contact == null || string.IsNullOrWhiteSpace(contact.FirstName) || contact.FirstName.Length > 200 || string.IsNullOrWhiteSpace(contact.LastName) || contact.LastName.Length > 200 || string.IsNullOrWhiteSpace(contact.Email) || contact.Email.Length > 254 || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(contact.Email) || string.IsNullOrWhiteSpace(contact.PhoneNumber) || contact.PhoneNumber.Length > 30 || contact.PhoneNumber.Count(char.IsAsciiDigit) < 7 || !new System.ComponentModel.DataAnnotations.PhoneAttribute().IsValid(contact.PhoneNumber)) Flag("InvalidContact","Provide a name, valid email and telephone number.");
        if (x.PaymentMethod switch { PaymentMethod.Cash => !state.Settings.IsCashPaymentEnabled, PaymentMethod.Card => !stripe.Enabled || !state.Settings.IsOnlinePaymentEnabled || cart.CurrencyCode != "GBP", _ => true }) Flag("PaymentMethodUnavailable","The selected payment method is unavailable.");
        if (cart.PaymentLocked) Flag("PaymentInProgress","Resolve the current payment session first.");
        if (customer == null && !state.Settings.IsGuestCheckoutEnabled) Flag("SignInRequired","Sign in before checkout.");
        if (cart.ExpiresAtUtc <= now) Flag("CartExpired","Create a new basket before checkout.");
        if (cart.CurrencyCode != state.Settings.CurrencyCode) Flag("CurrencyChanged","The restaurant currency changed. Start a new basket.");
        if (!Enum.IsDefined(x.OrderType) || cart.OrderType != x.OrderType || cart.RequestedFulfillmentAtUtc != requested) Flag("FulfillmentChanged","Select this method and time in your basket first.");
        Address? address = null; var instructions = x.DeliveryInstructions?.Trim();
        if (x.OrderType == OrderType.Delivery)
        {
            var input = x.DeliveryAddress;
            if (x.SavedAddressId is {} id)
            {
                if (customer == null || input != null) Flag("InvalidAddressSelection","Select one of your saved addresses or enter a new address.");
                else {
                    var saved = await db.CustomerAddresses.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id && a.CustomerId == customer.Id,ct);
                    if (saved != null) { var a = saved.Address; input = new(a.AddressLine1,a.AddressLine2,a.City,a.County,a.Postcode,a.CountryCode); instructions ??= saved.DeliveryInstructions; }
                }
            }
            if (input == null || !string.Equals(input.CountryCode,"GB",StringComparison.OrdinalIgnoreCase) || UkPostcode.Parse(input.Postcode) is not {} postcode || string.IsNullOrWhiteSpace(input.AddressLine1) || string.IsNullOrWhiteSpace(input.City)) Flag("InvalidDeliveryAddress","Enter a UK delivery address with a full postcode.");
            else { address = new(input.AddressLine1,input.AddressLine2,input.City,input.County,postcode.Full,"GB"); if (address.Postcode != cart.DeliveryPostcode) Flag("DeliveryPostcodeChanged","Update your basket's delivery postcode first."); }
        }
        else if (x.SavedAddressId != null || x.DeliveryAddress != null || instructions != null) Flag("UnexpectedDeliveryAddress","Remove delivery details for collection.");
        var ctx = x.OrderType == OrderType.Delivery ? await delivery.EvaluateAsync(state,address?.Postcode,requested,ct) : null;
        DateTimeOffset? estimate = null;
        if (x.OrderType == OrderType.Collection)
        {
            if (requested is {} time) { var decision = await availability.EvaluateScheduledAsync(time,x.OrderType,ct); if (!decision.Available) Flag(decision.Reason,"Collection is unavailable at the requested time."); else estimate=time; }
            else { var a = await availability.NowAsync(ct); if (!a.IsCollectionAvailable) Flag(a.AvailabilityReason == "Available" ? "CollectionDisabled" : a.AvailabilityReason,"Collection is currently unavailable."); else estimate=now.AddMinutes(a.EstimatedPreparationMinutes); }
        }
        var products = await catalogue.CartProducts(cart.Items.Select(i => i.ProductId).Distinct().ToArray(),requested,x.OrderType,ct);
        var promos = await baskets.Promotions(cart,ct);
        var q = pricing.Quote(cart,products,promos,state.Settings.MinimumOrderAmount,now,ctx);
        if (x.PaymentMethod == PaymentMethod.Card && q.Total is < 0.30m or > 999999.99m) Flag("UnsupportedCardAmount","This total is outside the supported GBP card range.");
        issues.AddRange(q.ValidationIssues); estimate ??= q.EstimatedDeliveryAtUtc;
        bool valid = issues.All(i => i.Category == "Pricing") && q.Total.HasValue && estimate.HasValue;
        var terms = Hash(new {contact,address,instructions,x.CustomerNotes,x.PaymentMethod,x.OrderType,requested,q.QuoteId,q.CurrencyCode,q.Subtotal,q.DiscountTotal,q.DeliveryCharge,q.Total,q.AppliedCoupon});
        var ticket = new Ticket(state.Location.Id,cart.Id,q.ConcurrencyVersion,owner,terms,now,now.AddMinutes(Math.Clamp(config.GetValue("Checkout:QuoteMinutes",5),1,15)));
        return new(new(cart.Id,q.ConcurrencyVersion,valid ? tokens.Protect(JsonSerializer.Serialize(ticket)) : null,valid ? ticket.Expires : null,contact,x.OrderType,requested,estimate,address,q.Items,q.Subtotal,q.DiscountTotal,q.DeliveryCharge,q.Total,q.CurrencyCode,q.AppliedOffer,issues.ToArray(),q.HasPriceChanges,valid),ticket,ctx?.Zone.ZoneId,promos,instructions);
    }
    private Task Lock(Guid id,CancellationToken ct) => db.Database.ExecuteSqlInterpolatedAsync($"SELECT [Id] FROM [restaurant].[Restaurants] WITH (UPDLOCK,HOLDLOCK) WHERE [Id]={id}",ct);
    public async Task<CheckoutPreview> PreviewAsync(CheckoutInput input,string? guest,CancellationToken ct)
    {
        var r = await restaurant.LocationAsync(false,ct);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);
        await Lock(r.Id,ct); var state = await restaurant.StateAsync(false,ct); var customer = await CustomerAsync(ct); var owner = Owner(customer,guest);
        var cart = await Current(r.Id,customer,owner,ct); var result = await Evaluate(input,state,customer,owner,cart,ct);
        await tx.CommitAsync(ct); return result.Preview;
    }
}