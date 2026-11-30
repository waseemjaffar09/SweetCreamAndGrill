using System.ComponentModel.DataAnnotations;
using SweetCreamAndGrill.Domain.Enums;

namespace SweetCreamAndGrill.Application.Features.Menus;

public sealed record ScheduleInput(DayOfWeek DayOfWeek,[Required] TimeOnly? StartTime,[Required] TimeOnly? EndTime,bool IsActive = true);
public sealed record ScheduleReplacement([Required,MaxLength(256)] ScheduleInput[] Schedules);
public interface ICatalogueSchedules
{
    Task<ScheduleInput[]> ReadAsync(Guid id,bool menu,CancellationToken ct);
    Task ReplaceAsync(Guid id,bool menu,ScheduleReplacement request,CancellationToken ct);
}
public interface ICatalogueAvailabilityService
{
    Task<Summary> EvaluateAsync(Guid productId,DateTimeOffset? fulfillmentTime,OrderType method,CancellationToken ct);
}