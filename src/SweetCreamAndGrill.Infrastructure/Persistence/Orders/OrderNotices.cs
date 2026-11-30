using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.Logging;
using SweetCreamAndGrill.Application.Features.Notifications;
using SweetCreamAndGrill.Domain.Entities.Orders;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Orders;

internal sealed class OrderNotice
{
    public Guid Id { get; init; }
    public Guid RestaurantId { get; init; }
    public Guid OrderId { get; init; }
    public long Version { get; init; }
    public required string Payload { get; init; }
    public DateTimeOffset Due { get; set; }
    public DateTimeOffset? Processed { get; set; }
    public int Attempts { get; set; }
    public Guid? Lease { get; set; }
    public string? Failure { get; set; }
    internal static void Enqueue(ApplicationDbContext db,Order o,string type,DateTimeOffset now,string? message=null)
    {
        var e=new OrderEvent(Guid.NewGuid(),type,o.Id,o.OrderNumber,o.OrderStatus,o.AdvanceTrackingVersion(now),now,message);
        db.Add(new OrderNotice{Id=e.EventId,RestaurantId=o.RestaurantId,OrderId=o.Id,Version=e.OrderVersion,Due=now,Payload=JsonSerializer.Serialize(e)});
    }
}
internal sealed class NoticeMapping:IEntityTypeConfiguration<OrderNotice>
{
    public void Configure(EntityTypeBuilder<OrderNotice> b) { b.ToTable("OrderNotifications","orders");b.HasKey(e=>e.Id);b.HasIndex(e=>new {e.OrderId,e.Version}).IsUnique();b.HasIndex(e=>e.Due).HasFilter("[Processed] IS NULL");b.HasOne<Order>().WithMany().HasForeignKey(e=>e.OrderId).OnDelete(DeleteBehavior.Restrict);b.Property(e=>e.Failure).HasMaxLength(100); }
}
internal sealed class NotificationQueue(ApplicationDbContext db,IOrderPublisher publisher,TimeProvider clock,ILogger<NotificationQueue> log):INotificationQueue
{
    public async Task<int> Dispatch(int batch,int maxAttempts,CancellationToken ct)
    {
        var now=clock.GetUtcNow();var rows=db.Set<OrderNotice>();var pending=rows.Where(e=>e.Processed==null && e.Attempts<maxAttempts && e.Due<=now);
        var ids=await pending.OrderBy(e=>e.Due).ThenBy(e=>e.Id).Take(batch).Select(e=>e.Id).ToArrayAsync(ct);
        foreach(var id in ids) {
            var lease=Guid.NewGuid();var until=clock.GetUtcNow().AddMinutes(2);
            if(await pending.Where(e=>e.Id==id).ExecuteUpdateAsync(s=>s.SetProperty(e=>e.Due,until).SetProperty(e=>e.Lease,lease),ct)==0)continue;
            var owned=rows.Where(e=>e.Id==id && e.Lease==lease);var e=await owned.AsNoTracking().SingleAsync(ct);
            try { using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);timeout.CancelAfter(TimeSpan.FromSeconds(30)); await publisher.Publish(e.RestaurantId,JsonSerializer.Deserialize<OrderEvent>(e.Payload)!,timeout.Token); var completed=clock.GetUtcNow(); await owned.ExecuteUpdateAsync(s=>s.SetProperty(n=>n.Processed,completed).SetProperty(n=>n.Lease,(Guid?)null),ct); log.LogDebug("Published committed event {EventId} for order {OrderId} restaurant {RestaurantId}",id,e.OrderId,e.RestaurantId); }
            catch(Exception ex) when(!ct.IsCancellationRequested) {var next=clock.GetUtcNow().AddSeconds(Math.Min(600,2<<Math.Min(e.Attempts,8)));await owned.ExecuteUpdateAsync(s=>s.SetProperty(n=>n.Attempts,n=>n.Attempts+1).SetProperty(n=>n.Due,next).SetProperty(n=>n.Lease,(Guid?)null).SetProperty(n=>n.Failure,"PublishFailed"),ct);log.LogWarning("Order notification {EventId} attempt {Attempt} failed ({FailureType})",id,e.Attempts+1,ex.GetType().Name);}
        }return ids.Length;
    }
}