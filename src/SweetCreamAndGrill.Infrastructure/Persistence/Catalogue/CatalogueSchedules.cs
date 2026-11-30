using Microsoft.EntityFrameworkCore;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Application.Features.Restaurant.Validators;
using SweetCreamAndGrill.Application.Features.Restaurant.DTOs;
using SweetCreamAndGrill.Domain.Entities.Menus;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Catalogue;

internal sealed partial class CatalogueService : ICatalogueSchedules
{
    private async Task CheckOwner(Guid r,Guid id,bool menu,CancellationToken ct)
    {
        if (menu) { if (!await M(r).AnyAsync(m => m.Id == id,ct)) throw new NotFoundException("Menu",id); }
        else await Parent(r,id,ct);
    }
    public async Task<ScheduleInput[]> ReadAsync(Guid id,bool menu,CancellationToken ct)
    {
        await CheckOwner(await Location(ct),id,menu,ct);
        return menu ? await db.MenuAvailabilitySchedules.AsNoTracking().Where(s => s.MenuId == id).OrderBy(s => s.DayOfWeek).ThenBy(s => s.StartTime).Select(s => new ScheduleInput(s.DayOfWeek,s.StartTime,s.EndTime,s.IsActive)).ToArrayAsync(ct)
            : await db.ProductAvailabilitySchedules.AsNoTracking().Where(s => s.ProductId == id).OrderBy(s => s.DayOfWeek).ThenBy(s => s.StartTime).Select(s => new ScheduleInput(s.DayOfWeek,s.StartTime,s.EndTime,s.IsActive)).ToArrayAsync(ct);
    }
    public Task ReplaceAsync(Guid id,bool menu,ScheduleReplacement request,CancellationToken ct) => Write(menu ? "MenuScheduleReplaced" : "ProductScheduleReplaced",async r =>
    {
        await CheckOwner(r,id,menu,ct);
        if (request.Schedules.Any(s => s == null)) throw ScheduleRules.Invalid("schedules","Supply valid intervals.");
        ScheduleRules.Weekly(request.Schedules.Select(s => new WeeklyInterval(s.DayOfWeek,s.StartTime,s.EndTime,false)).ToArray());
        var now = clock.GetUtcNow();
        if (menu)
        {
            await db.MenuAvailabilitySchedules.Where(s => s.MenuId == id).ExecuteDeleteAsync(ct);
            db.MenuAvailabilitySchedules.AddRange(request.Schedules.Select(s => new MenuAvailabilitySchedule(id,s.DayOfWeek,s.StartTime!.Value,s.EndTime!.Value,s.IsActive,now)));
        }
        else
        {
            await db.ProductAvailabilitySchedules.Where(s => s.ProductId == id).ExecuteDeleteAsync(ct);
            db.ProductAvailabilitySchedules.AddRange(request.Schedules.Select(s => new ProductAvailabilitySchedule(id,s.DayOfWeek,s.StartTime!.Value,s.EndTime!.Value,s.IsActive,now)));
        }
        return id;
    },ct);
}