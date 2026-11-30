using Microsoft.EntityFrameworkCore;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Application.Features.Orders;
using SweetCreamAndGrill.Domain.Enums;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Orders;

internal sealed partial class OrderManagement
{
    private static DateTimeOffset Boundary(DateOnly day,TimeZoneInfo zone)
    {
        var time=day.ToDateTime(TimeOnly.MinValue); while(zone.IsInvalidTime(time)) time=time.AddMinutes(1);
        return new DateTimeOffset(time,zone.IsAmbiguousTime(time)?zone.GetAmbiguousTimeOffsets(time).Max():zone.GetUtcOffset(time)).ToUniversalTime();
    }
    public async Task<DashboardSummary> Summary(bool financial,CancellationToken ct,string? period=null,DateOnly? from=null,DateOnly? through=null)
    {
        var state=await restaurant.StateAsync(false,ct);var now=clock.GetUtcNow();var zone=TimeZoneInfo.FindSystemTimeZoneById(state.Settings.TimeZoneId);var day=DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now,zone).DateTime);var start=Boundary(day,zone);var end=Boundary(day.AddDays(1),zone);var r=state.Location.Id;
        var (first,last)=period switch { null or "today"=>(day,day),"yesterday"=>(day.AddDays(-1),day.AddDays(-1)),"week"=>(day.AddDays(-6),day),"month"=>(day.AddDays(-29),day),"custom" when from.HasValue && through.HasValue=>(from.Value,through.Value),_=>throw CatalogueRules.Invalid("period","Choose a supported reporting period.") };
        if(first>last || last.DayNumber-first.DayNumber>=93 || first.Year<1900 || last.Year>9998)throw CatalogueRules.Invalid("period","Choose 1 to 93 calendar days.");
        start=Boundary(first,zone);end=Boundary(last.AddDays(1),zone);
        var orders=Scope(r).Where(o=>o.CreatedAtUtc>=start && o.CreatedAtUtc<end);
        var submitted=orders.Where(o=>db.OrderStatusHistory.Any(h=>h.OrderId==o.Id && h.NewStatus==OrderStatus.Pending));
        var q=financial||period!=null?submitted:Actionable(r).Where(o=>Live.Contains(o.OrderStatus));
        var counts=await q.GroupBy(o=>new {o.OrderStatus,o.OrderType}).Select(g=>new {g.Key.OrderStatus,g.Key.OrderType,N=g.Count()}).ToArrayAsync(ct);
        int Count(OrderStatus s)=>counts.Where(x=>x.OrderStatus==s).Sum(x=>x.N);
        var upcoming=await Actionable(r).CountAsync(o=>Live.Contains(o.OrderStatus) && o.RequestedFulfillmentAtUtc>now,ct);decimal? captured=null,refunded=null;
        if(financial){var payments=db.Payments.Where(p=>p.CurrencyCode==state.Settings.CurrencyCode && db.Orders.Any(o=>o.Id==p.OrderId && o.RestaurantId==r));captured=await payments.Where(p=>p.PaidAtUtc>=start && p.PaidAtUtc<end).SumAsync(p=>p.Amount,ct);refunded=await db.Refunds.Where(f=>f.RefundStatus==RefundStatus.Succeeded && f.ProcessedAtUtc>=start && f.ProcessedAtUtc<end && payments.Any(p=>p.Id==f.PaymentId)).SumAsync(f=>f.Amount,ct);}
        decimal? gross=null,cash=null,card=null;SalesDay[]? days=null;var n=counts.Sum(x=>x.N);
        if(financial){
            var money=submitted.Where(o=>o.CurrencyCode==state.Settings.CurrencyCode);
            var sqlZone=TimeZoneInfo.TryConvertIanaIdToWindowsId(zone.Id,out var windows)?windows:zone.Id;
            days=await money.GroupBy(o=>EF.Functions.AtTimeZone(o.CreatedAtUtc,sqlZone!).Date).Select(g=>new SalesDay(g.Key,g.Sum(o=>o.TotalAmount))).ToArrayAsync(ct);
            gross=days.Sum(x=>x.Gross);
            cash=await db.Payments.AsNoTracking().Where(p=>p.PaymentMethod==PaymentMethod.Cash && p.PaidAtUtc>=start && p.PaidAtUtc<end && p.CurrencyCode==state.Settings.CurrencyCode && db.Orders.Any(o=>o.Id==p.OrderId && o.RestaurantId==r)).SumAsync(p=>p.Amount,ct);card=captured-cash;
        }
        return new DashboardSummary(n,Count(OrderStatus.Pending),Count(OrderStatus.Accepted),Count(OrderStatus.Preparing),Count(OrderStatus.ReadyForCollection),Count(OrderStatus.OutForDelivery),Count(OrderStatus.Completed),Count(OrderStatus.Rejected),Count(OrderStatus.Cancelled),counts.Where(x=>x.OrderType==OrderType.Collection).Sum(x=>x.N),counts.Where(x=>x.OrderType==OrderType.Delivery).Sum(x=>x.N),upcoming,captured,refunded,captured-refunded,state.Settings.CurrencyCode){From=first,Through=last,Zone=zone.Id,AwaitingPayment=await orders.CountAsync(o=>o.OrderStatus==OrderStatus.AwaitingPayment,ct),Cash=cash,Card=card,Gross=gross,Average=financial?await submitted.Where(o=>o.CurrencyCode==state.Settings.CurrencyCode).AverageAsync(o=>(decimal?)o.TotalAmount,ct):null,Days=days?.OrderBy(x=>x.Day).ToArray()};
    }
}