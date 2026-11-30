using Microsoft.EntityFrameworkCore;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Domain.Enums;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Catalogue;

internal sealed partial class PublicCatalogue
{
    private sealed record Slot(Guid Owner,DayOfWeek Day,TimeOnly Start,TimeOnly End);
    private static bool Permits(IEnumerable<Slot> slots,DateTimeOffset local)
    {
        var day = local.DayOfWeek; var time = TimeOnly.FromDateTime(local.DateTime);
        bool restricted = false;
        foreach (var s in slots)
        {
            restricted = true;
            if (s.Start < s.End ? s.Day == day && time >= s.Start && time < s.End : (s.Day == day && time >= s.Start) || (((int)s.Day+1)%7 == (int)day && time < s.End)) return true;
        }
        return !restricted;
    }
    private async Task ApplyAvailability(Scope scope,Summary[] rows,DateTimeOffset? requested,OrderType? method,CancellationToken ct)
    {
        if (rows.Length == 0) return;
        var location = await restaurantAvailability.NowAsync(ct);
        var local = location.CurrentLocalTime;
        string? closed = location.CanOrderNow ? null : location.AvailabilityReason;
        if (requested is {} instant)
        {
            var decision = await restaurantAvailability.EvaluateScheduledAsync(instant,method!.Value,ct);
            local = TimeZoneInfo.ConvertTime(instant,TimeZoneInfo.FindSystemTimeZoneById(location.TimeZoneId));
            closed = decision.Available ? null : decision.Reason;
        }
        else if (closed == null && method.HasValue && !(method == OrderType.Collection ? location.IsCollectionAvailable : method == OrderType.Delivery && location.IsDeliveryAvailable)) closed = "FulfillmentUnavailable";
        var categories = scope.Categories.ToDictionary(x => x.Id,x => x.MenuId);
        var menus = rows.Select(p => categories[p.CategoryId]).Distinct().ToArray(); var products = rows.Select(p => p.ProductId).ToArray();
        var ms = (await db.MenuAvailabilitySchedules.AsNoTracking().Where(s => s.IsActive && menus.Contains(s.MenuId)).Select(s => new Slot(s.MenuId,s.DayOfWeek,s.StartTime,s.EndTime)).ToArrayAsync(ct)).ToLookup(s => s.Owner);
        var ps = (await db.ProductAvailabilitySchedules.AsNoTracking().Where(s => s.IsActive && products.Contains(s.ProductId)).Select(s => new Slot(s.ProductId,s.DayOfWeek,s.StartTime,s.EndTime)).ToArrayAsync(ct)).ToLookup(s => s.Owner);
        for (int i=0;i<rows.Length;i++)
        {
            var p = rows[i];
            string? reason = !p.IsAvailable ? "ProductUnavailable" : !Permits(ms[categories[p.CategoryId]],local) ? "MenuOutsideSchedule" : !Permits(ps[p.ProductId],local) ? "ProductOutsideSchedule" : p.HasVariants && p.MinimumPrice == null ? "VariantsUnavailable" : !p.IsOrderable ? "RequiredModifierUnavailable" : null;
            rows[i] = p with { IsCurrentlyAvailable = reason == null, IsOrderable = reason == null && closed == null, AvailabilityReason = reason ?? closed ?? "Available", AvailabilityMessage = reason != null ? "This item is unavailable at the selected time." : closed != null ? "Ordering is unavailable at the selected time." : "Available for ordering.", ThumbnailUrl = imagesStore.Thumbnail(p.PrimaryImageUrl) };
        }
    }
    public async Task<Summary> EvaluateAsync(Guid productId,DateTimeOffset? fulfillmentTime,OrderType method,CancellationToken ct)
    {
        var scope = await Load(null,ct);
        var rows = await Summaries(Products(scope).Where(p => p.Id == productId),scope.Currency,scope.Location).ToArrayAsync(ct);
        if (rows.Length == 0) throw new NotFoundException("Product",productId);
        await ApplyAvailability(scope,rows,fulfillmentTime,method,ct);
        return rows[0];
    }
}