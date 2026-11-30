using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Restaurant.DTOs;

namespace SweetCreamAndGrill.Application.Features.Restaurant.Validators;

public static class ScheduleRules
{
    public static ValidationException Invalid(string field, string message) => new(new Dictionary<string, string[]> { [field] = [message] });
    public static void Times(bool closed, TimeOnly? open, TimeOnly? close)
    {
        if (closed ? open.HasValue || close.HasValue : open == null || close == null || open == close)
            throw Invalid("hours", "Closed entries must omit both times; open entries require two different times.");
        if ((open?.Ticks ?? 0) % TimeSpan.TicksPerSecond != 0 || (close?.Ticks ?? 0) % TimeSpan.TicksPerSecond != 0)
            throw Invalid("hours", "Supply whole seconds.");
    }
    public static void Weekly(WeeklyInterval[] rows)
    {
        const long day = TimeSpan.TicksPerDay;
        var spans = new List<(long Start, long End)>();
        foreach (var row in rows)
        {
            if (row is null || !Enum.IsDefined(row.DayOfWeek)) throw Invalid("hours", "Invalid day of week.");
            Times(row.IsClosed, row.OpeningTime, row.ClosingTime);
            var start = (int)row.DayOfWeek * day + (row.OpeningTime?.Ticks ?? 0);
            var end = (int)row.DayOfWeek * day + (row.ClosingTime?.Ticks ?? day);
            if (end <= start) end += day;
            spans.Add((start, end));
            spans.Add((start + 7 * day, end + 7 * day));
        }
        long last = -1;
        foreach (var span in spans.OrderBy(s => s.Start))
        {
            if (span.Start < last) throw Invalid("hours", "Weekly intervals or closed days overlap.");
            last = span.End;
        }
    }
    public static void Special(SpecialInterval row, IEnumerable<SpecialHourDto> sameDate)
    {
        Times(row.IsClosed, row.OpeningTime, row.ClosingTime);
        foreach (var other in sameDate)
        {
            if (row.IsClosed || other.IsClosed) throw Invalid("hours", "A closure must be the only entry for its date.");
            long End(TimeOnly? a, TimeOnly? b) => b!.Value.Ticks + (b <= a ? TimeSpan.TicksPerDay : 0);
            if (row.OpeningTime!.Value.Ticks < End(other.OpeningTime, other.ClosingTime) && other.OpeningTime!.Value.Ticks < End(row.OpeningTime, row.ClosingTime))
                throw Invalid("hours", "Special intervals overlap.");
        }
    }
}