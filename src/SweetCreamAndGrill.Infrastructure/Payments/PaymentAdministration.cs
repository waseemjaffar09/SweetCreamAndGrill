using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Application.Features.Payments;
using SweetCreamAndGrill.Domain.Enums;
using RefundEntity=SweetCreamAndGrill.Domain.Entities.Payments.Refund;

namespace SweetCreamAndGrill.Infrastructure.Payments;

internal sealed partial class PaymentReconciliationService
{
    private static RefundView Map(RefundEntity f)=>new(f.Id,f.PaymentId,f.Amount,f.RefundStatus,f.Reason,f.CreatedAtUtc,f.ProcessedAtUtc);
    public async Task CancelUnpaid(Guid payment,CancellationToken ct)
    {
        var result=await SyncIntent(payment,"cancel",null,ct);
        if(result.Payment.Status!=PaymentStatus.Cancelled) throw new ConflictException("Cancellation was not confirmed. Refresh the order and reconcile the payment.");
    }
    public async Task<PaymentView[]> List(string? number,PaymentMethod? method,PaymentStatus? status,RefundStatus? refund,DateTimeOffset? from,DateTimeOffset? to,int page,int size,CancellationToken ct)
    {
        if(page<1 || size is <1 or >100 || (long)(page-1)*size>int.MaxValue || from>to) throw CatalogueRules.Invalid("filter","Invalid payment page or date range.");
        var r=(await restaurant.LocationAsync(false,ct)).Id;
        return await (from p in db.Payments.AsNoTracking() join o in db.Orders on p.OrderId equals o.Id where o.RestaurantId==r && (number==null || o.OrderNumber==number) && (method==null || p.PaymentMethod==method) && (status==null || p.PaymentStatus==status) && (refund==null || p.Refunds.Any(f=>f.RefundStatus==refund)) && (@from==null || p.CreatedAtUtc>=@from) && (to==null || p.CreatedAtUtc<to) orderby p.CreatedAtUtc descending,p.Id select new PaymentView(p.Id,o.Id,o.OrderNumber,p.PaymentMethod,p.PaymentStatus,p.Amount,p.CurrencyCode,p.ExpiresAtUtc,p.ReconciliationIssue,p.CreatedAtUtc)).Skip((page-1)*size).Take(size).ToArrayAsync(ct);
    }
    public async Task<PaymentView> Detail(Guid payment,bool reconcile,CancellationToken ct) { if(reconcile) return (await SyncIntent(payment,"admin",null,ct)).Payment; var (p,o)=await Load(payment,ct); return View(p,o); }
    public async Task<PaymentBalance> Balance(Guid payment,CancellationToken ct)
    {
        var restaurantId=(await restaurant.LocationAsync(false,ct)).Id;
        var p=await db.Payments.AsNoTracking().Include(p=>p.Refunds).SingleOrDefaultAsync(p=>p.Id==payment && db.Orders.Any(o=>o.Id==p.OrderId && o.RestaurantId==restaurantId),ct) ?? throw new NotFoundException("Payment",payment);
        var captured=p.IsCaptured?p.Amount:0m;
        return new(captured,p.RefundedAmount,captured-p.RefundedAmount-p.RefundableAmount,p.RefundableAmount,
            settings.Enabled && p.Provider=="Stripe" && p.ProviderPaymentId!=null && p.RefundableAmount>0 && p.ReconciliationIssue is (null or "CapturedAwaitingFulfillmentResolution"));
    }
    public async Task<RefundView[]> Refunds(Guid payment,CancellationToken ct) { _=await Load(payment,ct); return (await db.Refunds.AsNoTracking().Where(f=>f.PaymentId==payment).OrderByDescending(f=>f.CreatedAtUtc).ToArrayAsync(ct)).Select(Map).ToArray(); }
    public async Task<RefundView> Refund(Guid id,bool reconcile,CancellationToken ct) { var f=await db.Refunds.AsNoTracking().SingleOrDefaultAsync(f=>f.Id==id,ct) ?? throw new NotFoundException("Refund",id); _=await Load(f.PaymentId,ct); return reconcile ? await SyncRefund(f,null,ct) : Map(f); }
    public async Task<RefundView> CreateRefund(Guid payment,RefundInput input,string key,CancellationToken ct)
    {
        if(key.Length is <1 or >100 || !key.All(c=>char.IsAsciiLetterOrDigit(c)||c is '-' or '_') || string.IsNullOrWhiteSpace(input.Reason) || input.Reason.Length>500 || input.Amount<=0 || decimal.Round(input.Amount,2)!=input.Amount) throw CatalogueRules.Invalid("refund","Supply a valid key, reason and positive amount in whole pence.");
        var admin=actor.UserId ?? throw new ConflictException("Administrator required."); var (_,o)=await Load(payment,ct); RefundEntity f; var hash=Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(key)));
        await using(var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct)) {await Lock(o.RestaurantId,ct);
            var p=await db.Payments.Include(p=>p.Refunds).SingleAsync(p=>p.Id==payment,ct);
            if(!settings.Enabled || p.Provider!="Stripe" || !p.IsCaptured || p.ProviderPaymentId==null) throw new ConflictException("A verified Stripe capture is required.");
            var existing=p.Refunds.SingleOrDefault(x=>x.KeyHash==hash);
            if(existing!=null) { if(existing.Amount!=input.Amount || existing.Reason!=input.Reason.Trim()) throw new ConflictException("Refund idempotency key already used with different terms."); f=existing; }
            else { if(p.ReconciliationIssue is not (null or "CapturedAwaitingFulfillmentResolution")) throw new ConflictException("Resolve the provider discrepancy before refunding."); f=p.RequestRefund(input.Amount,input.Reason,clock.GetUtcNow()); f.AuditRequest(admin,hash); db.Refunds.Add(f); await db.SaveChangesAsync(ct); }
            await tx.CommitAsync(ct); }
        log.LogInformation("Refund {RefundId} reserved for payment {PaymentId} by {AdminId}",f.Id,payment,admin); db.ChangeTracker.Clear(); return await SyncRefund(f,null,ct);
    }
    private async Task<RefundView> SyncRefund(RefundEntity f,GatewayEvent? ev,CancellationToken ct)
    {
        var (snapshot,o)=await Load(f.PaymentId,ct); if(snapshot.Provider!="Stripe" || !snapshot.IsCaptured || snapshot.ProviderPaymentId==null) throw new ConflictException("Verified capture required.");
        if(f.ProviderRefundId==null && clock.GetUtcNow()-f.CreatedAtUtc>=TimeSpan.FromHours(23)) {await Hold(snapshot.Id,"RefundOutsideRetryWindow",ct); throw new ConflictException("Refund requires manual reconciliation.");}
        var evidence=f.ProviderRefundId!=null ? await gateway.RetrieveRefundAsync(f.ProviderRefundId,ct) : await gateway.CreateRefundAsync(snapshot.ProviderPaymentId,f.Id,Minor(f.Amount),ct);
        db.ChangeTracker.Clear(); await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct); await Lock(o.RestaurantId,ct); var now=clock.GetUtcNow();
        var p=await db.Payments.Include(p=>p.Refunds).SingleAsync(p=>p.Id==snapshot.Id,ct); var local=p.Refunds.Single(x=>x.Id==f.Id);
        var previous=p.PaymentStatus;
        if(ev!=null && await Seen(ev,ct)) {await tx.CommitAsync(ct); return Map(local);}
        if(evidence.Intent!=p.ProviderPaymentId || evidence.Amount!=Minor(f.Amount) || !string.Equals(evidence.Currency,p.CurrencyCode,StringComparison.OrdinalIgnoreCase) || evidence.Metadata.GetValueOrDefault("refund")!=f.Id.ToString() || ev!=null && ev.Resource!=evidence.Id || local.ProviderRefundId!=null && local.ProviderRefundId!=evidence.Id) p.FlagIssue("RefundFinancialMismatch");
        else if(local.RefundStatus==RefundStatus.Succeeded && evidence.Status is "failed" or "canceled") p.FlagIssue("RefundReversalRequiresReview");
        else if(local.RefundStatus is RefundStatus.Pending or RefundStatus.Processing) {
            if(local.RefundStatus==RefundStatus.Pending) p.MarkRefundProcessing(f.Id,evidence.Id,now);
            switch(evidence.Status) {case "succeeded":p.CompleteRefund(f.Id,evidence.Id,now);break; case "failed": case "canceled":p.FailRefund(f.Id,now);break;}
        }
        if(previous!=p.PaymentStatus) Persistence.Orders.OrderNotice.Enqueue(db,await db.Orders.SingleAsync(x=>x.Id==o.Id,ct),"OrderPaymentStatusChanged",now);
        if(ev!=null) Record(ev,p.Id); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); log.LogInformation("Refund {RefundId} provider reconciliation: {Status}",f.Id,local.RefundStatus); return Map(local);
    }
    private async Task RefundEvent(GatewayEvent ev,CancellationToken ct)
    {
        var id=await db.Payments.Where(p=>p.Provider=="Stripe" && p.ProviderPaymentId==ev.Parent).Select(p=>(Guid?)p.Id).SingleOrDefaultAsync(ct); if(id==null) return;
        var f=await db.Refunds.AsNoTracking().SingleOrDefaultAsync(f=>f.PaymentId==id && (f.ProviderRefundId==ev.Resource || f.Id==ev.Operation),ct);
        if(f!=null) {await SyncRefund(f,ev,ct); return;}
        var (_,o)=await Load(id.Value,ct); await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct); await Lock(o.RestaurantId,ct);
        if(!await Seen(ev,ct)) {var p=await db.Payments.SingleAsync(p=>p.Id==id,ct); if(ev.Type!="charge.refunded" || !await db.Refunds.AnyAsync(f=>f.PaymentId==id,ct)) p.FlagIssue("ExternalRefundRequiresReview"); Record(ev,p.Id); await db.SaveChangesAsync(ct);} await tx.CommitAsync(ct);
    }
}