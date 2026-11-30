using SweetCreamAndGrill.Application.Features.Restaurant.DTOs;
using SweetCreamAndGrill.Domain.Enums;

namespace SweetCreamAndGrill.Application.Features.Restaurant.Services;

public sealed class RestaurantAvailabilityService(IRestaurantRepository repository, TimeProvider clock)
{
    private sealed record Window(DateTimeOffset Start, DateTimeOffset End);
    private sealed class Calendar(WeeklyInterval[] weekly, SpecialHourDto[] special, TimeZoneInfo zone)
    {
        private readonly ILookup<DateOnly, SpecialHourDto> overrides = special.ToLookup(s => s.Date);
        private readonly DateOnly[] dates = special.Select(s => s.Date).Distinct().Order().ToArray();
        private readonly bool repeats = weekly.Any(w => !w.IsClosed);
        private IEnumerable<(TimeOnly Start, TimeOnly End)> Starts(DateOnly day) => overrides.Contains(day)
            ? overrides[day].Where(x => !x.IsClosed).Select(x => (x.OpeningTime!.Value, x.ClosingTime!.Value))
            : weekly.Where(x => x.DayOfWeek == day.DayOfWeek && !x.IsClosed).Select(x => (x.OpeningTime!.Value, x.ClosingTime!.Value));

        private DateTimeOffset Boundary(DateTime wall, bool opening)
        {
            while (zone.IsInvalidTime(wall)) wall = wall.AddSeconds(1);
            var offset = zone.IsAmbiguousTime(wall) ? (opening ? zone.GetAmbiguousTimeOffsets(wall).Max() : zone.GetAmbiguousTimeOffsets(wall).Min()) : zone.GetUtcOffset(wall);
            return new DateTimeOffset(wall, offset).ToUniversalTime();
        }
        private IEnumerable<Window> On(DateOnly day)
        {
            var midnight = day.ToDateTime(TimeOnly.MinValue);
            var ranges = Starts(day).Select(x => (Start: day.ToDateTime(x.Start), End: x.End < x.Start ? midnight.AddDays(1) : day.ToDateTime(x.End))).ToList();
            if (!overrides.Contains(day)) ranges.AddRange(Starts(day.AddDays(-1)).Where(x => x.End < x.Start).Select(x => (midnight, day.ToDateTime(x.End))));
            return ranges.Where(x => x.Start < x.End).Select(x => new Window(Boundary(x.Start, true), Boundary(x.End, false))).Where(w => w.End > w.Start).OrderBy(w => w.Start);
        }
        public bool Contains(DateTimeOffset instant) => On(DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, zone).DateTime)).Any(w => w.Start <= instant && instant < w.End);
        public (Window? Current, Window? Next, bool Unbounded) Around(DateTimeOffset instant)
        {
            var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, zone).DateTime);
            Window? current = null;
            var regularDays = 0;
            while (day.Year < 9999)
            {
                foreach (var w in On(day))
                {
                    if (w.End <= instant) continue;
                    if (current != null && w.Start <= current.End) current = current with { End = w.End > current.End ? w.End : current.End };
                    else if (w.Start > instant) return (current, w, false);
                    else current = w;
                }
                if (overrides.Contains(day) || overrides.Contains(day.AddDays(-1))) regularDays = 0; else regularDays++;
                day = day.AddDays(1);
                if (!repeats || regularDays >= 8)
                {
                    if (!repeats && overrides.Contains(day.AddDays(-1))) continue;
                    var next = Array.BinarySearch(dates, day);
                    if (next < 0) next = ~next;
                    if (next == dates.Length) return (current, null, repeats && regularDays >= 8 && current != null);
                    if (repeats && current != null && dates[next] > day) current = current with { End = Boundary(dates[next].ToDateTime(TimeOnly.MinValue), false) };
                    day = dates[next];
                    regularDays = 0;
                }
            }
            return (current, null, false);
        }
    }
    private async Task<(RestaurantState State, Calendar Calendar, SpecialHourDto[] Specials, WeeklyInterval[] Week, TimeZoneInfo Zone)> Load(DateTimeOffset now, CancellationToken ct)
    {
        var state = await repository.StateAsync(false, ct);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(state.Settings.TimeZoneId);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        var week = await repository.WeeklyAsync(state.Location.Id, ct);
        var special = await repository.SpecialAsync(state.Location.Id, today.AddDays(-1), null, ct);
        return (state, new Calendar(week, special, zone), special, week, zone);
    }
    public async Task<AvailabilityDto> NowAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var (state, calendar, specials, week, zone) = await Load(now, ct);
        var s = state.Settings;
        var local = TimeZoneInfo.ConvertTime(now, zone);
        var day = DateOnly.FromDateTime(local.DateTime);
        var (period, next, unbounded) = calendar.Around(now);
        var open = period != null;
        var enabled = state.Location.IsActive && s.IsAcceptingOrders && (s.IsCollectionEnabled || s.IsDeliveryEnabled);
        var can = open && enabled;
        bool scheduled = false;
        if (enabled && s.IsScheduledOrderingEnabled && s.MaximumScheduledOrderDays > 0)
        {
            var earliest = now.AddMinutes(Math.Max(1, s.EstimatedPreparationMinutes));
            var slot = calendar.Around(earliest);
            var first = slot.Current != null ? earliest : slot.Next?.Start;
            scheduled = first is { } time && DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time, zone).DateTime).DayNumber - day.DayNumber <= s.MaximumScheduledOrderDays;
        }
        var (reason, message) = !state.Location.IsActive ? ("RestaurantInactive", "Ordering is unavailable.") : !s.IsAcceptingOrders ? ("OrdersPaused", s.TemporaryClosureMessage ?? "Orders are paused.") : !enabled ? ("NoFulfillmentMethods", "No fulfillment methods are available.") : open ? ("Available", "Open for orders.") : specials.Any(x => x.Date == day && x.IsClosed) ? ("SpecialClosure", "The restaurant is closed today.") : week.Length == 0 && specials.Length == 0 ? ("ScheduleNotConfigured", "Opening times are unavailable.") : ("OutsideOpeningHours", "Currently outside opening hours.");
        return new(state.Location.Id, open, state.Location.IsActive && s.IsAcceptingOrders, can, can && s.IsDeliveryEnabled, can && s.IsCollectionEnabled, scheduled, local, s.TimeZoneId, next?.Start, unbounded ? null : period?.End, s.EstimatedPreparationMinutes, s.MinimumOrderAmount, reason, message);
    }
    public async Task<FulfillmentDecision> EvaluateScheduledAsync(DateTimeOffset requested, OrderType method, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var (state, calendar, _, _, zone) = await Load(now, ct);
        var s = state.Settings;
        int Day(DateTimeOffset time) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time, zone).DateTime).DayNumber;
        var reason = !state.Location.IsActive ? "RestaurantInactive" : !s.IsAcceptingOrders ? "OrdersPaused" : !s.IsOrderTypeEnabled(method) ? "FulfillmentUnavailable" : !s.IsScheduledOrderingEnabled ? "SchedulingDisabled" : requested <= now || requested < now.AddMinutes(s.EstimatedPreparationMinutes) ? "InsufficientLeadTime" : Day(requested) - Day(now) > s.MaximumScheduledOrderDays ? "BeyondSchedulingHorizon" : !calendar.Contains(requested) ? "OutsideOpeningHours" : "Available";
        return new(reason == "Available", reason);
    }
}