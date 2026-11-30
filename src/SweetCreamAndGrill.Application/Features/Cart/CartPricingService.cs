using System.Security.Cryptography;
using System.Text.Json;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Modifiers;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Domain.Entities.Cart;
using SweetCreamAndGrill.Domain.Entities.Promotions;
using SweetCreamAndGrill.Domain.Enums;
using Basket = SweetCreamAndGrill.Domain.Entities.Cart.Cart;

namespace SweetCreamAndGrill.Application.Features.Cart;

public sealed record PromotionSnapshot(Offer[] Offers,ILookup<Guid,Guid> Products,Coupon? Coupon);
public sealed class CartPricingService(ProductCustomizationValidator validator)
{
    public static Selection[] Picks(CartItem item) => item.Modifiers.GroupBy(m => m.ModifierGroupId).OrderBy(g => g.Key).Select(g => new Selection(g.Key,g.Select(m => m.ModifierOptionId).Order().ToArray())).ToArray();
    public CartResponse Quote(Basket cart,Dictionary<Guid,ProductDetails> products,PromotionSnapshot promotions,decimal minimum,DateTimeOffset now,Delivery.DeliveryContext? delivery = null)
    {
        var issues = new List<CartIssue>(); var lines = new List<LineQuote>();
        foreach (var item in cart.Items.OrderBy(i => i.Id))
        {
            var picks = Picks(item); var details = products.GetValueOrDefault(item.ProductId); Preview? current = null;
            if (details == null) issues.Add(new("Item","ProductNotFound","This product is no longer visible.",item.Id));
            else
            {
                try { current = validator.Validate(details,new(item.ProductId,item.ProductVariantId,item.Quantity,picks,item.SpecialInstructions)); }
                catch (ValidationException e)
                {
                    foreach (var (field,messages) in e.Errors) issues.Add(new("Item",field == "productVariantId" ? "VariantUnavailable" : field == "productId" ? "ProductSoldOut" : "ModifierConfigurationChanged",string.Join(" ",messages),item.Id));
                }
                if (!details.Product.IsOrderable) issues.Add(new(details.Product.IsCurrentlyAvailable ? "Checkout" : "Item",details.AvailabilityReason,details.Product.AvailabilityMessage,item.Id));
            }
            bool changed = current != null && (current.CustomizedUnitPrice != item.LastQuotedUnitPrice || current.ModifierTotalPerUnit != item.LastQuotedModifierTotal || current.SelectedModifiers.Any(m => item.Modifiers.Single(x => x.ModifierOptionId == m.ModifierOptionId).LastQuotedAdditionalPrice != m.AdditionalPrice));
            if (changed) issues.Add(new("Pricing","PriceChanged","Review the new item price.",item.Id));
            lines.Add(new(item.Id,item.ProductId,item.ProductVariantId,details?.Product.Name,details?.Product.PrimaryImageUrl,item.Quantity,item.SpecialInstructions,picks,current,details?.AvailabilityReason ?? "ProductNotFound",item.LastQuotedUnitPrice,item.LastQuotedModifierTotal,changed));
        }
        var subtotal = lines.Sum(l => l.Pricing?.LineTotal ?? 0m);
        var coupon = promotions.Coupon; bool hasCode = cart.Coupons.Count != 0;
        DiscountQuote? offer = null;
        foreach (var o in promotions.Offers.Where(o => o.IsValidAt(now) && o.DiscountValue > 0 && (hasCode ? coupon?.CanBeUsed == true && coupon.OfferId == o.Id : o.IsAutomatic)).OrderBy(o => o.Id))
        {
            var eligible = o.OfferType == OfferType.OrderDiscount ? subtotal : lines.Where(l => promotions.Products[o.Id].Contains(l.ProductId)).Sum(l => l.Pricing?.LineTotal ?? 0m);
            decimal amount = o.CalculateDiscount(eligible);
            if (amount > (offer?.Amount ?? 0)) offer = new(o.Id,o.Name,amount);
        }
        if (hasCode && offer == null) issues.Add(new("Promotion","CouponInvalid","The promotional code is not eligible. Remove it or change your basket."));
        decimal discount = offer?.Amount ?? 0;
        if (offer?.OfferId != cart.QuotedOfferId || discount != cart.QuotedDiscount) issues.Add(new("Pricing","PromotionChanged","Review the current discount."));
        decimal required = delivery == null && cart.OrderType == OrderType.Delivery ? minimum : 0, remaining = Math.Max(0,required-subtotal);
        if (remaining > 0) issues.Add(new("Checkout","MinimumOrderNotMet","The delivery minimum has not been reached."));
        if (delivery == null && cart.OrderType == null) issues.Add(new("Checkout","FulfillmentRequired","Select collection or delivery."));
        if (delivery == null && cart.OrderType == OrderType.Delivery) issues.Add(new("Checkout","DeliveryVerificationRequired","Delivery eligibility and charge have not been calculated."));
        if (lines.Count == 0) issues.Add(new("Checkout","EmptyCart","Add an item before checkout."));
        var food = subtotal-discount;
        var version = Convert.ToBase64String(cart.Version);
        var fingerprint = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { cart.Id,version,cart.OrderType,cart.RequestedFulfillmentAtUtc,offer,prices = lines.Select(l => new { l.CartItemId,l.Quantity,basePrice = l.Pricing?.BaseUnitPrice,extras = l.Pricing?.SelectedModifiers.OrderBy(m => m.ModifierOptionId).Select(m => new { m.ModifierOptionId,m.AdditionalPrice }) }) })));
        var result = new CartResponse(cart.Id,cart.CurrencyCode,cart.OrderType,cart.RequestedFulfillmentAtUtc,lines.ToArray(),lines.Sum(l => l.Quantity),subtotal,discount,food,cart.OrderType == OrderType.Collection ? 0m : null,cart.OrderType == OrderType.Collection ? food : null,offer,coupon?.Code,required,remaining,issues.Any(i => i.Category == "Pricing"),issues.Any(i => i.Category == "Item"),issues.Count == 0,issues.ToArray(),cart.ExpiresAtUtc,version,fingerprint);
        return delivery == null ? result : Delivery.DeliveryPricingService.Apply(result,delivery,cart.AcceptedDeliveryTerms);
    }
}