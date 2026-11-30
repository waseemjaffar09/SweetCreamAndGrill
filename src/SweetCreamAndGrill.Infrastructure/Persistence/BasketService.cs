using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Authentication;
using SweetCreamAndGrill.Application.Features.Cart;
using SweetCreamAndGrill.Application.Features.Delivery;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Application.Features.Modifiers;
using SweetCreamAndGrill.Application.Features.Restaurant.Services;
using SweetCreamAndGrill.Domain.Entities.Cart;
using Basket = SweetCreamAndGrill.Domain.Entities.Cart.Cart;

namespace SweetCreamAndGrill.Infrastructure.Persistence;

internal sealed class BasketService(ApplicationDbContext db,IRestaurantRepository restaurant,ICurrentUserService user,ICartCatalogue catalogue,ProductCustomizationValidator validator,CartPricingService pricing,DeliveryEligibilityService delivery,CartLimits limits,TimeProvider clock,ILogger<BasketService> log) : ICartService
{
    internal IQueryable<Basket> Active(Guid location) => db.Set<Basket>().Where(c => c.RestaurantId == location && c.Status == CartStatus.Active).Include(c => c.Items).ThenInclude(i => i.Modifiers).Include(c => c.Coupons).AsSplitQuery();
    internal static string? GuestHash(string? token) => token is { Length:64 } && token.All(char.IsAsciiHexDigit) ? Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(token))) : null;
    private static ModifierQuote[] Snap(CartItem i) => i.Modifiers.Select(m => new ModifierQuote(m.ModifierGroupId,m.ModifierOptionId,m.LastQuotedAdditionalPrice)).ToArray();
    internal async Task<PromotionSnapshot> Promotions(Basket c,CancellationToken ct)
    {
        var cid = c.Coupons.SingleOrDefault()?.CouponId;
        var coupon = cid.HasValue ? await db.Coupons.AsNoTracking().SingleOrDefaultAsync(x => x.Id == cid,ct) : null;
        var applied = coupon?.OfferId;
        var offers = await db.Offers.AsNoTracking().Where(o => o.RestaurantId == c.RestaurantId && (o.IsAutomatic || o.Id == applied)).ToArrayAsync(ct);
        var ids = offers.Select(o => o.Id).ToArray();
        var links = await db.OfferProducts.AsNoTracking().Where(p => ids.Contains(p.OfferId)).Select(p => new { p.OfferId,p.ProductId }).ToArrayAsync(ct);
        return new(offers,links.ToLookup(p => p.OfferId,p => p.ProductId),coupon);
    }
    public async Task<CartResult> ExecuteAsync(CartCommand cmd,string? guestToken,string? version,CancellationToken ct)
    {
        var now = clock.GetUtcNow(); var location = await restaurant.LocationAsync(false,ct);
        var hash = GuestHash(guestToken);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT [Id] FROM [restaurant].[Restaurants] WITH (UPDLOCK,HOLDLOCK) WHERE [Id]={location.Id}",ct);
        var state = await restaurant.StateAsync(false,ct);
        Guid? customer = null;
        if (user.IsAuthenticated)
        {
            var identity = user.UserId ?? throw new ConflictException("A customer identity is required.");
            customer = await db.Customers.Where(c => c.IsActive && c.IdentityUserId == identity).Select(c => (Guid?)c.Id).SingleOrDefaultAsync(ct) ?? throw new ConflictException("A customer profile is required.");
        }
        var active = Active(location.Id);
        var cart = customer.HasValue ? await active.SingleOrDefaultAsync(c => c.CustomerId == customer,ct) : hash == null ? null : await active.SingleOrDefaultAsync(c => c.GuestTokenHash == hash && c.CustomerId == null,ct);
        if (cart?.PaymentLocked == true) throw new ConflictException("Resolve the open payment session before accessing the basket.");
        bool expired = cart != null && cart.ExpiresAtUtc <= now;
        if (expired) { cart!.MarkExpired(now); await db.SaveChangesAsync(ct); log.LogInformation("Cart expired {CartId}",cart.Id); cart = null; }
        string? cookie = null;
        var lifetime = TimeSpan.FromDays(customer == null ? limits.GuestDays : limits.CustomerDays);
        bool created = cart == null;
        if (cart == null)
        {
            if (cmd.Action is not (CartAction.Create or CartAction.Merge)) { await tx.CommitAsync(ct); if (expired) throw CatalogueRules.Invalid("cart","CartExpired: create a new basket."); throw new NotFoundException("Cart","current"); }
            if (customer == null)
            {
                if (cmd.Action == CartAction.Merge) throw new ConflictException("Customer sign-in required.");
                cookie = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)); hash = Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(cookie)));
            }
            cart = new Basket(location.Id,customer,customer.HasValue ? null : hash,state.Settings.CurrencyCode,now,lifetime); db.Add(cart);
        }
        var c = cart;
        bool preview = cmd.Action == CartAction.DeliveryQuote;
        bool mutation = !preview && cmd.Action is not (CartAction.Get or CartAction.Validate or CartAction.Create);
        Basket? guest = null;
        if (cmd.Action == CartAction.Merge && customer.HasValue && hash != null) guest = await active.SingleOrDefaultAsync(g => g.CustomerId == null && g.GuestTokenHash == hash,ct);
        var notices = new List<CartIssue>();
        if (guest?.PaymentLocked == true) throw new ConflictException("Resolve the guest payment session before merging.");
        if (guest != null && guest.ExpiresAtUtc <= now) { guest.MarkExpired(now); guest = null; notices.Add(new("Merge","CartExpired","The guest basket expired.")); }
        if (cmd.Action == CartAction.Merge && guest == null) mutation = false;
        if (!created && mutation && version?.Trim('"') != Convert.ToBase64String(c.Version)) { log.LogWarning("Stale cart revision {CartId}",c.Id); throw new ConflictException("Reload the basket before changing it."); }
        if (guest != null)
        {
            if (c.CurrencyCode != guest.CurrencyCode) throw new ConflictException("Cart currencies differ.");
            foreach (var i in guest.Items) c.Put(null,i.ProductId,i.ProductVariantId,i.Quantity,i.SpecialInstructions,i.LastQuotedUnitPrice,Snap(i),now);
            if (guest.Coupons.SingleOrDefault() is {} code)
            {
                if (c.Coupons.Count == 0) c.SetCoupon(code.CouponId,now);
                else if (c.Coupons.Single().CouponId != code.CouponId) notices.Add(new("Merge","CustomerCouponRetained","Your customer basket code was retained instead of the guest code."));
            }
            if (c.OrderType == null && guest.OrderType.HasValue && (guest.OrderType != OrderType.Delivery || guest.DeliveryPostcode != null)) c.SetFulfillment(guest.OrderType.Value,guest.RequestedFulfillmentAtUtc,now,guest.DeliveryPostcode);
            guest.MarkMerged(now);
        }
        if (cmd.Action == CartAction.Fulfillment) c.SetFulfillment(cmd.Fulfillment!.OrderType,cmd.Fulfillment.RequestedFulfillmentAtUtc,now,cmd.Fulfillment.DeliveryPostcode);
        var method = preview ? OrderType.Delivery : c.OrderType;
        var time = preview ? cmd.Fulfillment!.RequestedFulfillmentAtUtc : c.RequestedFulfillmentAtUtc;
        var context = method == OrderType.Delivery ? await delivery.EvaluateAsync(state,preview ? cmd.Fulfillment!.DeliveryPostcode : c.DeliveryPostcode,time,ct) : null;
        var ids = c.Items.Select(i => i.ProductId).Concat(cmd.Input == null ? [] : new[]{cmd.Input.ProductId}).Distinct().ToArray();
        var products = await catalogue.CartProducts(ids,time,method,ct);
        CartItem Line() => c.Items.SingleOrDefault(i => i.Id == cmd.ItemId) ?? throw new NotFoundException("Cart item",cmd.ItemId);
        switch (cmd.Action)
        {
            case CartAction.Add: case CartAction.Update:
                var input = cmd.Input!; if (cmd.Action == CartAction.Update) _ = Line();
                if (!products.TryGetValue(input.ProductId,out var product)) throw new NotFoundException("Product",input.ProductId);
                var quote = validator.Validate(product,new(input.ProductId,input.ProductVariantId,input.Quantity,input.SelectedModifierGroups,input.SpecialInstructions));
                c.Put(cmd.ItemId,input.ProductId,input.ProductVariantId,input.Quantity,input.SpecialInstructions?.Trim(),quote.CustomizedUnitPrice,quote.SelectedModifiers.Select(m => new ModifierQuote(m.ModifierGroupId,m.ModifierOptionId,m.AdditionalPrice)),now); break;
            case CartAction.Quantity:
                var line = Line(); c.Put(line.Id,line.ProductId,line.ProductVariantId,cmd.Quantity!.Value,line.SpecialInstructions,line.LastQuotedUnitPrice,Snap(line),now); break;
            case CartAction.Remove: c.RemoveItem(Line().Id,now); break;
            case CartAction.Clear: c.Clear(now); break;
            case CartAction.RemoveCoupon: c.SetCoupon(null,now); break;
            case CartAction.Coupon:
                var text = Domain.Entities.Promotions.Coupon.NormalizeCode(cmd.Coupon!);
                var id = await (from cp in db.Coupons join o in db.Offers on cp.OfferId equals o.Id where o.RestaurantId == location.Id && cp.Code == text select (Guid?)cp.Id).SingleOrDefaultAsync(ct) ?? throw CatalogueRules.Invalid("coupon","Code is not eligible.");
                c.SetCoupon(id,now); break;
        }
        if (c.Items.Count > limits.Lines || c.Items.Any(i => i.Quantity > limits.LineQuantity) || c.Items.Sum(i => (long)i.Quantity) > limits.TotalQuantity) throw CatalogueRules.Invalid("items","Basket quantity or line limit exceeded. No changes were saved.");
        var promos = await Promotions(c,ct);
        CartResponse Summary() => pricing.Quote(c,products,promos,state.Settings.MinimumOrderAmount,now,context);
        var result = Summary();
        if (cmd.Action == CartAction.Coupon && result.AppliedOffer == null) throw CatalogueRules.Invalid("coupon","Code is not eligible.");
        if (cmd.Action == CartAction.Accept)
        {
            if (result.QuoteId != cmd.QuoteId || result.Items.Any(i => i.Pricing == null)) throw new ConflictException("The quotation changed or contains invalid items. Review it again.");
            foreach (var l in result.Items) c.AcceptItem(l.CartItemId,l.Pricing!.CustomizedUnitPrice,l.Pricing.SelectedModifiers.Select(m => new ModifierQuote(m.ModifierGroupId,m.ModifierOptionId,m.AdditionalPrice)).ToArray(),now);
            c.AcceptDiscount(result.AppliedOffer?.OfferId,result.DiscountTotal,now);
            if (context != null) c.AcceptDeliveryTerms(result.DeliverySignature ?? throw new ConflictException("Delivery pricing is unavailable."),now);
        }
        if (mutation) { c.RefreshExpiration(now,lifetime); if (!created) db.Entry(c).Property(x => x.UpdatedAtUtc).IsModified = true; }
        try { await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); }
        catch (DbUpdateConcurrencyException) { log.LogWarning("Cart concurrency conflict {CartId}",c.Id); throw new ConflictException("Reload the basket before changing it."); }
        result = Summary();
        if (!preview && result.DeliverySignature != null && result.DeliverySignature != c.AcceptedDeliveryTerms && mutation) log.LogInformation("Delivery terms require review for cart {CartId} in restaurant {RestaurantId}, zone {ZoneId}",c.Id,location.Id,context?.Zone.ZoneId);
        if (customer == null && !state.Settings.IsGuestCheckoutEnabled) result = result with { CanProceedToCheckout = false, ValidationIssues = [.. result.ValidationIssues,new("Checkout","SignInRequired","Sign in before checkout.")] };
        if (created || guest != null || cmd.Action is CartAction.Coupon or CartAction.RemoveCoupon or CartAction.Accept) log.LogInformation("Cart {Operation} committed for {CartId}",cmd.Action,c.Id);
        return new(result with { ValidationIssues = [..result.ValidationIssues,..notices] },cookie,cmd.Action == CartAction.Merge);
    }
}