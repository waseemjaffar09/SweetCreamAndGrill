using SweetCreamAndGrill.Domain.Enums;
namespace SweetCreamAndGrill.Application.Features.Notifications;

public sealed record OrderEvent(Guid EventId,string EventType,Guid OrderId,string? OrderNumber,OrderStatus OrderStatus,long OrderVersion,DateTimeOffset OccurredAtUtc,string? Message);
public interface IOrderPublisher { Task Publish(Guid restaurant,OrderEvent notice,CancellationToken ct); }
public interface INotificationQueue { Task<int> Dispatch(int batch,int maxAttempts,CancellationToken ct); }