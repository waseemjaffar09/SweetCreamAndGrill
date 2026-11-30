using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Authentication;
using SweetCreamAndGrill.Application.Features.Cart;
using SweetCreamAndGrill.Application.Features.Delivery;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Application.Features.Modifiers;
using SweetCreamAndGrill.Application.Features.Payments;
using SweetCreamAndGrill.Application.Features.Restaurant.Services;
using SweetCreamAndGrill.Domain.Entities.Orders;
using SweetCreamAndGrill.Domain.Entities.Payments;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Infrastructure.Persistence;
using SweetCreamAndGrill.Infrastructure.Persistence.Checkout;
using Basket=SweetCreamAndGrill.Domain.Entities.Cart.Cart;

namespace SweetCreamAndGrill.Infrastructure.Payments;

internal sealed partial class PaymentReconciliationService(ApplicationDbContext db,IPaymentGateway gateway,StripeSettings settings,IRestaurantRepository restaurant,CustomerOrders orders,ICurrentUserService actor,ICartCatalogue catalogue,ProductCustomizationValidator validator,RestaurantAvailabilityService availability,DeliveryEligibilityService delivery,TimeProvider clock,ILogger<PaymentReconciliationService> log) : IPaymentOperations
{
    private static long Minor(decimal amount) => checked((long)(Domain.ValueObjects.Money.Round(amount)*100m));
    private static PaymentView View(Payment p,Order o) => new(p.Id,o.Id,o.OrderNumber,p.PaymentMethod,p.PaymentStatus,p.Amount,p.CurrencyCode,p.ExpiresAtUtc,p.ReconciliationIssue,p.CreatedAtUtc);
    private Task Lock(Guid id,CancellationToken ct) => db.Database.ExecuteSqlInterpolatedAsync($"SELECT [Id] FROM [restaurant].[Restaurants] WITH (UPDLOCK,HOLDLOCK) WHERE [Id]={id}",ct);
    public async Task<PaymentMethod[]> Methods(CancellationToken ct)
    {
        var s=(await restaurant.StateAsync(false,ct)).Settings; var methods=new List<PaymentMethod>(); if(s.IsCashPaymentEnabled) methods.Add(PaymentMethod.Cash); if(settings.Enabled && s.IsOnlinePaymentEnabled && s.CurrencyCode=="GBP") methods.Add(PaymentMethod.Card); return methods.ToArray();
    }
    private async Task<(Payment Payment,Order Order)> Load(Guid id,CancellationToken ct)
    {
        var r=(await restaurant.LocationAsync(false,ct)).Id;
        var row=await (from p in db.Payments.AsNoTracking() join o in db.Orders.AsNoTracking() on p.OrderId equals o.Id where p.Id==id && o.RestaurantId==r select new {p,o}).SingleOrDefaultAsync(ct) ?? throw new NotFoundException("Payment",id); return(row.p,row.o);
    }
    public async Task<PaymentSession> Customer(Guid order,string? guest,string action,CancellationToken ct)
    {
        _=await orders.Status(order,guest,ct);
        var id=await db.Payments.Where(p=>p.OrderId==order).OrderByDescending(p=>p.CreatedAtUtc).Select(p=>p.Id).FirstAsync(ct);
        if(action=="status") return new(await Detail(id,false,ct),null,null,null);
        return await SyncIntent(id,action,null,ct);
    }
    private async Task<bool> Fulfillable(Order order,Basket cart,CancellationToken ct)
    {
        var s=await restaurant.StateAsync(false,ct); if(!s.Settings.IsOnlinePaymentEnabled) return false;
        if(order.OrderType==OrderType.Delivery) { var d=await delivery.EvaluateAsync(s,order.DeliveryAddress?.Postcode,order.RequestedFulfillmentAtUtc,ct); if(!d.Coverage.IsDeliveryCurrentlyAvailable) return false; }
        else if(order.RequestedFulfillmentAtUtc is {} t ? !(await availability.EvaluateScheduledAsync(t,order.OrderType,ct)).Available : !(await availability.NowAsync(ct)).IsCollectionAvailable) return false;
        var products=await catalogue.CartProducts(cart.Items.Select(i=>i.ProductId).Distinct().ToArray(),order.RequestedFulfillmentAtUtc,order.OrderType,ct);
        foreach(var i in cart.Items) { if(!products.TryGetValue(i.ProductId,out var product) || !product.Product.IsOrderable) return false; try { validator.Validate(product,new(i.ProductId,i.ProductVariantId,i.Quantity,CartPricingService.Picks(i),i.SpecialInstructions)); } catch(ValidationException) { return false; } } return true;
    }
    private async Task<PaymentSession> SyncIntent(Guid id,string action,GatewayEvent? ev,CancellationToken ct)
    {
        var (snapshot,order)=await Load(id,ct); if(snapshot.Provider!="Stripe" || !settings.Enabled) throw new ConflictException("Stripe payment unavailable.");
        var create=snapshot.ProviderPaymentId==null; var now=clock.GetUtcNow();
        if(action is "intent" or "retry")
        {
            if(snapshot.IsCaptured || snapshot.PaymentStatus==PaymentStatus.Cancelled || snapshot.ReconciliationIssue!=null || order.CancellationRequestedBy!=null || order.OrderStatus!=OrderStatus.AwaitingPayment) throw new ConflictException("This order cannot accept another payment.");
            if(now<snapshot.ExpiresAtUtc) {
                var cartId=await db.Set<CheckoutReceipt>().Where(r=>r.OrderId==order.Id).Select(r=>r.CartId).SingleAsync(ct);
                var basket=await db.Set<Basket>().AsNoTracking().Include(c=>c.Items).ThenInclude(i=>i.Modifiers).SingleAsync(c=>c.Id==cartId,ct);
                if(!basket.PaymentLocked || !await Fulfillable(order,basket,ct)) throw new ConflictException("Order is no longer available for payment. Cancel this session before changing the basket.");
            }
        }
        if(create && now-snapshot.CreatedAtUtc>=TimeSpan.FromHours(23)) { await Hold(id,"ProviderOperationOutsideRetryWindow",ct); throw new ConflictException("Provider identification requires manual reconciliation."); }
        var evidence=create ? await gateway.CreatePaymentIntentAsync(new(order.RestaurantId,order.Id,id,Minor(order.TotalAmount)),ct) : await gateway.RetrievePaymentIntentAsync(snapshot.ProviderPaymentId!,ct);
        bool matches=!evidence.Live && evidence.Id==(snapshot.ProviderPaymentId??evidence.Id) && evidence.Amount==Minor(order.TotalAmount) && snapshot.Amount==order.TotalAmount && snapshot.CurrencyCode==order.CurrencyCode && string.Equals(evidence.Currency,order.CurrencyCode,StringComparison.OrdinalIgnoreCase) && evidence.Metadata.GetValueOrDefault("payment")==id.ToString() && evidence.Metadata.GetValueOrDefault("order")==order.Id.ToString() && evidence.Metadata.GetValueOrDefault("restaurant")==order.RestaurantId.ToString() && (ev==null || ev.Resource==evidence.Id);
        if(matches && !snapshot.IsCaptured && (action=="cancel" || order.CancellationRequestedBy!=null || now>=snapshot.ExpiresAtUtc) && evidence.Status is "requires_payment_method" or "requires_action" or "requires_confirmation" or "requires_capture") { var expected=evidence.Id; evidence=await gateway.CancelPaymentIntentAsync(expected,id,ct); matches=evidence.Id==expected && !evidence.Live && evidence.Amount==Minor(order.TotalAmount) && string.Equals(evidence.Currency,order.CurrencyCode,StringComparison.OrdinalIgnoreCase); }
        db.ChangeTracker.Clear(); await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct); await Lock(order.RestaurantId,ct);
        var p=await db.Payments.SingleAsync(p=>p.Id==id,ct); var o=await db.Orders.SingleAsync(o=>o.Id==p.OrderId,ct); now=clock.GetUtcNow();
        var oldPayment=p.PaymentStatus; var oldOrder=o.OrderStatus;
        if(ev!=null && await Seen(ev,ct)) {await tx.CommitAsync(ct); return new(View(p,o),null,null,null);}
        if(!matches || p.ProviderPaymentId!=null && p.ProviderPaymentId!=evidence.Id || evidence.Status=="succeeded" && evidence.Received!=Minor(p.Amount)) p.FlagIssue("ProviderFinancialMismatch");
        else {
            p.BindIntent(evidence.Id);
            if(!p.IsCaptured && p.PaymentStatus!=PaymentStatus.Cancelled && evidence.Status is "succeeded" or "canceled")
            {
                var receipt=await db.Set<CheckoutReceipt>().SingleAsync(x=>x.OrderId==o.Id,ct); var cart=await db.Set<Basket>().Include(c=>c.Items).ThenInclude(i=>i.Modifiers).SingleAsync(c=>c.Id==receipt.CartId,ct);
                bool paid=evidence.Status=="succeeded";
                if(paid) { p.MarkPaid(now,evidence.Id); if(o.CancellationRequestedBy==null && now<p.ExpiresAtUtc && await Fulfillable(o,cart,ct) && p.ReconciliationIssue==null) o.ConfirmPayment(now); else p.FlagIssue("CapturedAwaitingFulfillmentResolution"); }
                else {p.Cancel(now); o.Cancel(o.CancellationReason??"Payment cancelled",now,o.CancellationRequestedBy?.ToString()); receipt.Released=true;}
                if(receipt.CouponReserved) { var coupon=await db.Coupons.SingleAsync(c=>c.Id==receipt.CouponId,ct); coupon.ResolveReservation(paid,now); receipt.CouponReserved=false; log.LogInformation("Coupon reservation resolved for order {OrderId}, redeemed {Redeemed}",o.Id,paid); }
                cart.ResolvePayment(paid,now);
            }
            else if(p.PaymentStatus==PaymentStatus.Pending && evidence.Status=="processing") p.MarkProcessing(evidence.Id,now);
        }
        if(oldPayment!=p.PaymentStatus) Persistence.Orders.OrderNotice.Enqueue(db,o,"OrderPaymentStatusChanged",now);
        if(oldOrder!=o.OrderStatus) Persistence.Orders.OrderNotice.Enqueue(db,o,o.OrderStatus==OrderStatus.Pending?"NewOrderReceived":"OrderCancelled",now);
        if(ev!=null) Record(ev,id); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        log.LogInformation("Stripe payment {PaymentId} for order {OrderId}: {ProviderState}, local {Status}, issue {Issue}",id,o.Id,evidence.Status,p.PaymentStatus,p.ReconciliationIssue);
        bool expose=(action is "intent" or "retry") && p.ReconciliationIssue==null && !p.IsCaptured && p.PaymentStatus!=PaymentStatus.Cancelled && now<p.ExpiresAtUtc && o.OrderStatus==OrderStatus.AwaitingPayment && evidence.Status is "requires_action" or "requires_confirmation" or "requires_payment_method";
        return new(View(p,o),expose ? evidence.ClientSecret : null,expose ? settings.PublishableKey : null,evidence.Status);
    }
    private async Task Hold(Guid id,string issue,CancellationToken ct) { var (p,o)=await Load(id,ct); await using var tx=await db.Database.BeginTransactionAsync(ct); await Lock(o.RestaurantId,ct); await db.Payments.Where(x=>x.Id==p.Id).ExecuteUpdateAsync(set=>set.SetProperty(x=>x.ReconciliationIssue,issue),ct); await tx.CommitAsync(ct); log.LogWarning("Payment {PaymentId} requires reconciliation: {Issue}",id,issue); }
    private async Task<bool> Seen(GatewayEvent ev,CancellationToken ct) => await db.Set<StripeEventReceipt>().AnyAsync(x=>x.EventId==ev.Id,ct);
    private void Record(GatewayEvent ev,Guid id) => db.Add(new StripeEventReceipt { EventId=ev.Id,EventType=ev.Type,ReceivedAtUtc=clock.GetUtcNow(),PaymentId=id });
    public async Task Webhook(string body,string signature,CancellationToken ct)
    {
        GatewayEvent ev; try {ev=gateway.Verify(body,signature);} catch(ValidationException){log.LogWarning("Invalid Stripe signature or event environment"); throw;}
        if(await Seen(ev,ct)) {log.LogInformation("Duplicate Stripe event {EventId}",ev.Id); return;}
        if(ev.Type is "payment_intent.succeeded" or "payment_intent.processing" or "payment_intent.payment_failed" or "payment_intent.canceled") {
            var id=await db.Payments.Where(p=>p.Provider=="Stripe" && p.ProviderPaymentId==ev.Resource).Select(p=>(Guid?)p.Id).SingleOrDefaultAsync(ct) ?? ev.Operation;
            if(id.HasValue) await SyncIntent(id.Value,"webhook",ev,ct);
        } else if(ev.Type is "refund.created" or "refund.updated" or "refund.failed" or "charge.refunded") await RefundEvent(ev,ct);
    }
}