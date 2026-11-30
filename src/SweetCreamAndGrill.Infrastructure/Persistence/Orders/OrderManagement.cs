using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Authentication;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Application.Features.Orders;
using SweetCreamAndGrill.Application.Features.Payments;
using SweetCreamAndGrill.Application.Features.Restaurant.Services;
using SweetCreamAndGrill.Domain.Entities.Orders;
using SweetCreamAndGrill.Domain.Entities.Payments;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Infrastructure.Persistence.Checkout;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Orders;

internal sealed partial class OrderManagement(ApplicationDbContext db,IRestaurantRepository restaurant,ICurrentUserService user,TimeProvider clock,CustomerOrders customerOrders,IPaymentOperations finance,ILogger<OrderManagement> log) : IOrderManagement
{
    private IQueryable<Order> Scope(Guid r)=>db.Orders.AsNoTracking().Where(o=>o.RestaurantId==r);
    private IQueryable<Order> Actionable(Guid r)=>Scope(r).Where(o=>o.OrderNumber!=null && db.Payments.Count(p=>p.OrderId==o.Id)==1 && db.Payments.Any(p=>p.OrderId==o.Id && p.Amount==o.TotalAmount && p.CurrencyCode==o.CurrencyCode && p.ReconciliationIssue==null && ((p.PaymentMethod==PaymentMethod.Cash && (p.PaymentStatus==PaymentStatus.Pending || p.PaymentStatus==PaymentStatus.Paid)) || (p.PaymentMethod==PaymentMethod.Card && p.Provider=="Stripe" && p.ProviderPaymentId!=null && p.PaidAtUtc!=null && p.PaymentStatus==PaymentStatus.Paid && !p.Refunds.Any(f=>f.RefundStatus==RefundStatus.Pending || f.RefundStatus==RefundStatus.Processing)))));
    private static readonly OrderStatus[] Live=[OrderStatus.Pending,OrderStatus.Accepted,OrderStatus.Preparing,OrderStatus.ReadyForCollection,OrderStatus.OutForDelivery];
    private async Task<Guid> Location(CancellationToken ct)=>(await restaurant.LocationAsync(false,ct)).Id;
    public async Task<Page<OperationalOrder>> List(OrderFilter f,bool live,CancellationToken ct)
    {
        var r=await Location(ct); var q=live ? Actionable(r).Where(o=>Live.Contains(o.OrderStatus)) : Scope(r);
        if(f.Page is <1 or >1000000 || f.PageSize is <1 or >100 || f.From>f.To || f.RequestedFrom>f.RequestedTo) throw CatalogueRules.Invalid("filter","Invalid page or date range.");
        if(f.Number!=null) q=q.Where(o=>o.OrderNumber==f.Number); if(f.Status!=null) q=q.Where(o=>o.OrderStatus==f.Status); if(f.Type!=null) q=q.Where(o=>o.OrderType==f.Type);
        if(f.Method!=null || f.Payment!=null) q=q.Where(o=>db.Payments.Any(p=>p.OrderId==o.Id && (f.Method==null || p.PaymentMethod==f.Method) && (f.Payment==null || p.PaymentStatus==f.Payment)));
        if(f.From!=null) q=q.Where(o=>o.CreatedAtUtc>=f.From); if(f.To!=null) q=q.Where(o=>o.CreatedAtUtc<f.To);
        if(f.RequestedFrom!=null) q=q.Where(o=>o.RequestedFulfillmentAtUtc>=f.RequestedFrom); if(f.RequestedTo!=null) q=q.Where(o=>o.RequestedFulfillmentAtUtc<f.RequestedTo);
        if(f.Scheduled.HasValue) q=q.Where(o=>o.RequestedFulfillmentAtUtc.HasValue==f.Scheduled); if(f.Customer!=null) q=q.Where(o=>(o.CustomerFirstName+" "+o.CustomerLastName).Contains(f.Customer));
        var total=await q.CountAsync(ct); var sorted=live ? q.OrderBy(o=>o.OrderStatus!=OrderStatus.Pending).ThenBy(o=>o.RequestedFulfillmentAtUtc??o.EstimatedFulfillmentAtUtc??o.CreatedAtUtc) : f.Sort switch {
            "CreatedAtUtc"=>f.Descending?q.OrderByDescending(o=>o.CreatedAtUtc):q.OrderBy(o=>o.CreatedAtUtc),"OrderNumber"=>f.Descending?q.OrderByDescending(o=>o.OrderNumber):q.OrderBy(o=>o.OrderNumber),"TotalAmount"=>f.Descending?q.OrderByDescending(o=>o.TotalAmount):q.OrderBy(o=>o.TotalAmount),"RequestedFulfillmentAtUtc"=>f.Descending?q.OrderByDescending(o=>o.RequestedFulfillmentAtUtc):q.OrderBy(o=>o.RequestedFulfillmentAtUtc),"EstimatedFulfillmentAtUtc"=>f.Descending?q.OrderByDescending(o=>o.EstimatedFulfillmentAtUtc):q.OrderBy(o=>o.EstimatedFulfillmentAtUtc),_=>throw CatalogueRules.Invalid("sort","Unsupported order sort field.") };
        var rows=await sorted.ThenBy(o=>o.Id).Skip((f.Page-1)*f.PageSize).Take(f.PageSize).Select(o=>new OperationalOrder(o.Id,o.OrderNumber,o.OrderType,o.OrderStatus,db.Payments.Where(p=>p.OrderId==o.Id).OrderByDescending(p=>p.CreatedAtUtc).Select(p=>(PaymentMethod?)p.PaymentMethod).FirstOrDefault(),db.Payments.Where(p=>p.OrderId==o.Id).OrderByDescending(p=>p.CreatedAtUtc).Select(p=>(PaymentStatus?)p.PaymentStatus).FirstOrDefault(),o.CustomerFirstName+" "+o.CustomerLastName,o.OrderItems.Sum(i=>i.Quantity),o.TotalAmount,o.CurrencyCode,o.CreatedAtUtc,o.RequestedFulfillmentAtUtc,o.EstimatedFulfillmentAtUtc,o.CustomerNotes,o.DeliveryAddress==null?null:o.DeliveryAddress.Postcode)).ToArrayAsync(ct);
        return new(rows,f.Page,f.PageSize,total);
    }
    public async Task<HistoryEntry[]> History(Guid id,CancellationToken ct)
    {
        var r=await Location(ct); if(!await Scope(r).AnyAsync(o=>o.Id==id,ct)) throw new NotFoundException("Order",id);
        return await db.OrderStatusHistory.AsNoTracking().Where(h=>h.OrderId==id).OrderBy(h=>h.ChangedAtUtc).ThenBy(h=>h.Id).Select(h=>new HistoryEntry(h.Id,h.PreviousStatus,h.NewStatus,h.ChangedAtUtc,h.ChangedBy,h.Notes)).ToArrayAsync(ct);
    }
    private IEnumerable<string> Allowed(Order o,Payment? p,bool valid)
    {
        if(p==null) yield break;
        if(user.AssignedRoles.Contains(Roles.Admin) && o.OrderStatus==OrderStatus.AwaitingPayment && p.Provider=="Stripe" && !p.IsCaptured && p.ReconciliationIssue==null) yield return "cancel";
        if(valid && o.OrderStatus==OrderStatus.Pending) yield return "accept";
        if(o.OrderStatus==OrderStatus.Pending && (p.IsCaptured || p.PaymentMethod==PaymentMethod.Cash)) yield return "reject";
        if(user.AssignedRoles.Contains(Roles.Admin) && o.OrderStatus is OrderStatus.Pending or OrderStatus.Accepted && (p.IsCaptured || p.PaymentMethod==PaymentMethod.Cash)) yield return "cancel";
        if(!valid || !Live.Contains(o.OrderStatus)) yield break;
        if(o.CanTransitionTo(OrderStatus.Preparing)) yield return "start-preparation";
        if(o.CanTransitionTo(OrderStatus.ReadyForCollection)) yield return "ready-for-collection";
        if(o.CanTransitionTo(OrderStatus.OutForDelivery)) yield return "out-for-delivery";
        if(o.CanTransitionTo(OrderStatus.Completed)) yield return "complete";
        if(p.PaymentMethod==PaymentMethod.Cash && p.PaymentStatus==PaymentStatus.Pending) yield return "confirm-cash-payment";
    }
    public async Task<ManagedOrder> Details(Guid id,CancellationToken ct)
    {
        var r=await Location(ct); var q=Scope(r); var details=await customerOrders.DetailsFrom(q,id,ct); var o=await q.Where(o=>o.Id==id).Select(o=>new {Order=o,Version=EF.Property<byte[]>(o,"RowVersion")}).SingleAsync(ct);
        var payments=await db.Payments.AsNoTracking().Where(p=>p.OrderId==id).Take(2).ToArrayAsync(ct); var p=payments.Length==1?payments[0]:null;
        return new(details,o.Order.CustomerEmail,o.Order.CustomerPhoneNumber,o.Order.CustomerNotes,o.Order.DeliveryInstructions,p==null?[]:await finance.Refunds(p.Id,ct),p?.ReconciliationIssue,await History(id,ct),Allowed(o.Order,p,await Actionable(r).AnyAsync(x=>x.Id==id,ct)).ToArray(),Convert.ToBase64String(o.Version));
    }
    public async Task Act(Guid id,string action,OrderActionInput x,string? version,CancellationToken ct)
    {
        var operatorId=user.UserId??throw new ConflictException("Operator required."); var r=await Location(ct); Guid? refundId=null;
        await using(var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct)) {
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT [Id] FROM [restaurant].[Restaurants] WITH (UPDLOCK,HOLDLOCK) WHERE [Id]={r}",ct);
            var o=await db.Orders.SingleOrDefaultAsync(o=>o.Id==id && o.RestaurantId==r,ct)??throw new NotFoundException("Order",id);
            var ps=await db.Payments.Include(p=>p.Refunds).Where(p=>p.OrderId==id).Take(2).ToArrayAsync(ct); if(ps.Length!=1) throw new ConflictException("Resolve the order's payment configuration first."); var p=ps[0];
            if(action=="confirm-cash-payment" && p.PaymentMethod==PaymentMethod.Cash && p.PaymentStatus==PaymentStatus.Paid && o.OrderStatus is not (OrderStatus.Cancelled or OrderStatus.Rejected)) return;
            if(version?.Trim('"')!=Convert.ToBase64String(db.Entry(o).Property<byte[]>("RowVersion").CurrentValue!)) {log.LogWarning("Stale order {OrderId} for operator {OperatorId}",id,operatorId); throw new ConflictException("Reload the order and supply its current If-Match version.");}
            if(!Allowed(o,p,await Actionable(r).AnyAsync(a=>a.Id==id,ct)).Contains(action)) throw new ConflictException("Action not available for this order and payment state.");
            if(action=="cancel" && o.OrderStatus==OrderStatus.AwaitingPayment)
            {
                if(x.Reason?.Trim() is not {Length:>=3} requestedReason) throw CatalogueRules.Invalid("reason","Supply a meaningful reason.");
                o.RequestUnpaidCancellation(requestedReason,operatorId,clock.GetUtcNow()); await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);await tx.DisposeAsync();db.ChangeTracker.Clear();await finance.CancelUnpaid(p.Id,ct);return;
            }
            var now=clock.GetUtcNow(); var actor=operatorId.ToString(); var estimate=x.Estimate?.ToUniversalTime()??(x.PreparationMinutes is {} m?now.AddMinutes(m):(DateTimeOffset?)null);
            if(x.Estimate!=null && x.PreparationMinutes!=null || estimate<=now || estimate>now.AddDays(30) || estimate<o.RequestedFulfillmentAtUtc || estimate!=null && action is not ("accept" or "out-for-delivery")) throw CatalogueRules.Invalid("estimate","Supply one valid future fulfillment estimate.");
            var old=p.PaymentStatus; var name="OrderStatusChanged";
            switch(action) {
                case "accept":o.Accept(now,estimate??(o.EstimatedFulfillmentAtUtc>now?o.EstimatedFulfillmentAtUtc:null),actor,x.Message);break;
                case "reject":case "cancel":
                    if(x.Reason?.Trim() is not {Length:>=3} reason) throw CatalogueRules.Invalid("reason","Supply a meaningful reason.");
                    if(action=="reject") o.Reject(reason,now,actor); else o.Cancel(reason,now,actor); name=action=="reject"?"OrderRejected":"OrderCancelled";
                    if(p.PaymentMethod==PaymentMethod.Cash) {if(p.IsCaptured)p.FlagIssue("CashRefundRequired"); else if(p.PaymentStatus==PaymentStatus.Pending)p.Cancel(now);}
                    else if(p.IsCaptured && p.RefundableAmount>0) {
                        if(p.Provider!="Stripe" || p.ProviderPaymentId==null || p.ReconciliationIssue!=null) p.FlagIssue("CancellationRefundRequiresReview");
                        else {var f=p.RequestRefund(p.RefundableAmount,"Restaurant "+action,now); f.AuditRequest(operatorId,Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(id.ToByteArray())));db.Refunds.Add(f); refundId=f.Id;}
                    }break;
                case "start-preparation":o.StartPreparation(now,actor);break;
                case "ready-for-collection":o.MarkReadyForCollection(now,actor);break;
                case "out-for-delivery":o.MarkOutForDelivery(now,actor,estimate);break;
                case "complete":if(p.PaymentMethod==PaymentMethod.Cash && !p.IsCaptured) {if(!x.CashReceived)throw new ConflictException("Explicit cash receipt confirmation required.");p.ConfirmCash(operatorId,now);} o.Complete(now,actor);break;
                case "confirm-cash-payment":p.ConfirmCash(operatorId,now);break;
            }
            if(p.PaymentStatus!=old) OrderNotice.Enqueue(db,o,"OrderPaymentStatusChanged",now);
            if(action!="confirm-cash-payment") OrderNotice.Enqueue(db,o,name,now,action=="accept"?x.Message:null);
            try {await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);} catch(DbUpdateConcurrencyException){throw new ConflictException("Order or payment changed. Reload before retrying.");}
        }
        log.LogInformation("Order {OrderId} restaurant {RestaurantId} action {Action} operator {OperatorId} refund {RefundId}",id,r,action,operatorId,refundId);
        if(refundId is {} fId) {db.ChangeTracker.Clear(); try {await finance.Refund(fId,true,ct);} catch(ConflictException){log.LogWarning("Committed order {OrderId}: refund {RefundId} requires reconciliation",id,fId);} }
    }
}