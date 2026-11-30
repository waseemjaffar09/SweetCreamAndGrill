using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Checkout;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Application.Features.Orders;
using SweetCreamAndGrill.Domain.Entities.Orders;
using SweetCreamAndGrill.Domain.Entities.Payments;
using SweetCreamAndGrill.Domain.Enums;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Checkout;

internal sealed partial class CheckoutService
{
    private static string? Grant(string? guest,Guid order) => guest == null ? null : Convert.ToHexString(HMACSHA256.HashData(Convert.FromHexString(guest),Encoding.ASCII.GetBytes("SCG:guest-order:"+order.ToString("N"))));
    public async Task<Placement> PlaceAsync(PlaceInput input,string key,string? guest,CancellationToken ct)
    {
        if (key.Length is < 1 or > 100 || !key.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.')) throw CatalogueRules.Invalid("Idempotency-Key","Use 1–100 ASCII letters, digits, periods, underscores or hyphens.");
        Ticket ticket;
        try { ticket = JsonSerializer.Deserialize<Ticket>(tokens.Unprotect(input.CheckoutQuoteId)) ?? throw new CryptographicException(); }
        catch (Exception error) when (error is CryptographicException or JsonException or FormatException) { throw new ConflictException("InvalidCheckoutQuote: preview checkout again."); }
        var r = await restaurant.LocationAsync(false,ct);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);
        await Lock(r.Id,ct); var customer = await CustomerAsync(ct); var owner = Owner(customer,guest);
        if (owner != ticket.Owner || ticket.Restaurant != r.Id) throw new NotFoundException("Checkout","current");
        var keyHash = Hash(key); var requestHash = Hash(input); var receipts = db.Set<CheckoutReceipt>();
        var prior = await receipts.AsNoTracking().Where(p => p.CartId == ticket.Cart && p.Owner == owner && (!p.Released || p.KeyHash == keyHash)).OrderByDescending(p => p.KeyHash == keyHash).FirstOrDefaultAsync(ct);
        if (prior != null)
        {
            if (prior.KeyHash != keyHash || prior.RequestHash != requestHash) { log.LogInformation("Duplicate placement prevented for cart {CartId}",ticket.Cart); throw new ConflictException(prior.KeyHash == keyHash ? "IdempotencyKeyConflict: checkout details differ." : "CartAlreadyConverted: order already submitted."); }
            var secret = customer == null ? Grant(guest,prior.OrderId) : null;
            var original = await orders.Details(prior.OrderId,secret,ct); await tx.CommitAsync(ct);
            log.LogInformation("Checkout replay for cart {CartId} order {OrderId}",ticket.Cart,prior.OrderId);
            return new(original,true,null,null,secret,prior.GuestExpires);
        }
        var cart = await Current(r.Id,customer,owner,ct);
        if (cart.Id != ticket.Cart) throw new ConflictException("CartChanged: preview the current basket.");
        log.LogInformation("Checkout started for restaurant {RestaurantId} cart {CartId} user {UserId}",r.Id,cart.Id,user.UserId);
        var state = await restaurant.StateAsync(false,ct); var e = await Evaluate(input.Checkout,state,customer,owner,cart,ct); var p = e.Preview; var now = clock.GetUtcNow();
        string? conflict = now >= ticket.Expires ? "CheckoutQuoteExpired" : ticket.Version != e.Ticket.Version ? "CartVersionChanged" : !p.CanPlaceOrder ? "CheckoutUnavailable" : ticket.Terms != e.Ticket.Terms ? "CheckoutQuoteChanged" : null;
        if (conflict != null) { log.LogInformation("Checkout blocked for cart {CartId}: {Reason}",cart.Id,conflict); return new(null,false,p,conflict,null,null); }
        var who = p.Contact!;
        var order = new Order(r.Id,p.OrderType,p.CurrencyCode,who.FirstName,who.LastName,who.Email,who.PhoneNumber,now,customer?.Id,user.UserId?.ToString());
        var prefix = config["Checkout:OrderPrefix"] ?? "SCG";
        if (prefix.Length is < 1 or > 16 || !prefix.All(char.IsAsciiLetterOrDigit)) throw new InvalidOperationException("Configure a valid Checkout:OrderPrefix.");
        var numbers = await db.Database.SqlQueryRaw<long>("SELECT NEXT VALUE FOR [orders].[CheckoutOrderNumber] AS [Value]").ToListAsync(ct);
        var local = TimeZoneInfo.ConvertTime(now,TimeZoneInfo.FindSystemTimeZoneById(state.Settings.TimeZoneId));
        order.AssignOrderNumber(FormattableString.Invariant($"{prefix}-{local:yyyyMMdd}-{numbers.Single():D4}"),now);
        if (p.DeliveryAddress != null) order.SetDeliveryDetails(p.DeliveryAddress,e.Instructions,now);
        order.SetCustomerNotes(input.Checkout.CustomerNotes,now); order.SetRequestedFulfillmentTime(p.RequestedFulfillmentAtUtc,now); order.SetSubmissionEstimate(p.EstimatedFulfillmentAtUtc!.Value,now);
        var ids = p.Items.Select(i => i.ProductId).Distinct().ToArray(); var vids = p.Items.Where(i => i.ProductVariantId.HasValue).Select(i => i.ProductVariantId!.Value).Distinct().ToArray();
        var mods = p.Items.SelectMany(i => i.Pricing!.SelectedModifiers).ToArray(); var gids = mods.Select(m => m.ModifierGroupId).Distinct().ToArray(); var oids = mods.Select(m => m.ModifierOptionId).Distinct().ToArray();
        var products = await db.Products.AsNoTracking().Where(i => ids.Contains(i.Id)).ToDictionaryAsync(i => i.Id,ct);
        var variants = await db.ProductVariants.AsNoTracking().Where(i => vids.Contains(i.Id)).ToDictionaryAsync(i => i.Id,ct);
        var groups = await db.ModifierGroups.AsNoTracking().Where(i => gids.Contains(i.Id)).ToDictionaryAsync(i => i.Id,ct);
        var options = await db.ModifierOptions.AsNoTracking().Where(i => oids.Contains(i.Id)).ToDictionaryAsync(i => i.Id,ct);
        foreach (var line in p.Items)
        {
            var quoted = line.Pricing!; var item = order.AddItem(products[line.ProductId],line.ProductVariantId is {} v ? variants[v] : null,line.Quantity,now,quoted.SelectedModifiers.Select(m => new SelectedModifier(groups[m.ModifierGroupId],options[m.ModifierOptionId])),line.SpecialInstructions);
            if (item.TotalPrice != quoted.LineTotal || item.UnitPrice != quoted.BaseUnitPrice || item.ModifierTotal != quoted.ModifierTotalPerUnit) throw new ConflictException("CheckoutPriceChanged: review the updated basket.");
        }
        order.ApplyDiscount(p.DiscountAmount,now); order.SetDeliveryCharge(p.DeliveryCharge!.Value,now);
        if (order.Subtotal != p.Subtotal || order.TotalAmount != p.TotalAmount) throw new ConflictException("CheckoutPriceChanged: review the updated basket.");
        var card = input.Checkout.PaymentMethod == PaymentMethod.Card;
        order.Submit(now,user.UserId?.ToString(),card); db.Add(order); var payment = new Payment(order.Id,input.Checkout.PaymentMethod,order.Total,now,card ? "Stripe" : null); db.Add(payment);
        if (card) payment.OpenCardSession(now.AddMinutes(stripe.PaymentSessionExpirationMinutes));
        var coupon = e.Promotions.Coupon;
        if (coupon != null) { var tracked = await db.Coupons.SingleAsync(c => c.Id == coupon.Id,ct); if (card) tracked.Reserve(now); else tracked.RecordUsage(now); }
        var secretNew = customer == null ? Grant(guest,order.Id) : null; var offer = e.Promotions.Offers.SingleOrDefault(o => o.Id == p.AppliedPromotion?.OfferId);
        var receipt = new CheckoutReceipt { CartId=cart.Id,OrderId=order.Id,Owner=owner,KeyHash=keyHash,RequestHash=requestHash,GuestAccessHash=BasketService.GuestHash(secretNew),GuestExpires=customer == null ? now.AddDays(Math.Clamp(config.GetValue("Checkout:GuestAccessDays",30),1,365)) : null,
            OfferId=offer?.Id,OfferName=offer?.Name,DiscountType=offer?.DiscountType.ToString(),CouponId=coupon?.Id,CouponCode=coupon?.Code,ZoneId=e.Zone,ZoneName=e.Zone == null ? null : await db.DeliveryZones.Where(z => z.Id == e.Zone && z.RestaurantId == r.Id).Select(z => z.Name).SingleAsync(ct),MerchantJson=JsonSerializer.Serialize(new Merchant(state.Location.Name,state.Location.PhoneNumber,state.Location.Email,p.OrderType == OrderType.Collection ? state.Location.Address : null)) };
        receipt.CouponReserved=card && coupon != null; db.Add(receipt); if (card) cart.LockPayment(now); else cart.MarkConverted(now);
        if(!card) Persistence.Orders.OrderNotice.Enqueue(db,order,"NewOrderReceived",now);
        try { await db.SaveChangesAsync(ct); var confirmation = await orders.Details(order.Id,secretNew,ct); await tx.CommitAsync(ct);
            log.LogInformation("Checkout committed {OrderNumber} {OrderId} for restaurant {RestaurantId}, cart {CartId}, payment {PaymentId}, awaiting card {Card}, coupon {CouponId}",order.OrderNumber,order.Id,r.Id,cart.Id,payment.Id,card,coupon?.Id);
            return new(confirmation,false,null,null,secretNew,receipt.GuestExpires); }
        catch (DbUpdateConcurrencyException) { log.LogWarning("Checkout concurrency conflict for cart {CartId}",cart.Id); throw new ConflictException("CheckoutConcurrencyConflict: preview the basket again."); }
    }
}