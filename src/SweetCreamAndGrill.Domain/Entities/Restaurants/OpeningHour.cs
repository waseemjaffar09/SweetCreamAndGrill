using SweetCreamAndGrill.Domain.Common;
using SweetCreamAndGrill.Domain.Exceptions;

namespace SweetCreamAndGrill.Domain.Entities.Restaurants;

/// <summary>
/// A regular weekly opening interval in restaurant-local time.
/// Multiple intervals per day are supported by multiple records.
/// When <see cref="ClosingTime"/> is earlier than or equal to <see cref="OpeningTime"/> the interval ends on the following day.
/// </summary>
public sealed class OpeningHour : BaseEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private OpeningHour()
    {
    }
#pragma warning restore CS8618

    private OpeningHour(Guid restaurantId, DayOfWeek dayOfWeek)
    {
        RestaurantId = Guard.NotEmpty(restaurantId, "Restaurant");
        DayOfWeek = Guard.DefinedEnum(dayOfWeek, "Day of week");
    }

    public Guid RestaurantId { get; private set; }

    public DayOfWeek DayOfWeek { get; private set; }

    public TimeOnly? OpeningTime { get; private set; }

    public TimeOnly? ClosingTime { get; private set; }

    public bool IsClosed { get; private set; }

    public bool EndsNextDay => !IsClosed && ClosingTime <= OpeningTime;

    public static OpeningHour Open(Guid restaurantId, DayOfWeek dayOfWeek, TimeOnly openingTime, TimeOnly closingTime)
    {
        var openingHour = new OpeningHour(restaurantId, dayOfWeek);
        openingHour.SetTimes(openingTime, closingTime);
        return openingHour;
    }

    public static OpeningHour Closed(Guid restaurantId, DayOfWeek dayOfWeek)
    {
        var openingHour = new OpeningHour(restaurantId, dayOfWeek);
        openingHour.MarkClosed();
        return openingHour;
    }

    public void SetTimes(TimeOnly openingTime, TimeOnly closingTime)
    {
        if (openingTime == closingTime)
        {
            throw new DomainException("Opening and closing times must differ.");
        }

        OpeningTime = openingTime;
        ClosingTime = closingTime;
        IsClosed = false;
    }

    public void MarkClosed()
    {
        OpeningTime = null;
        ClosingTime = null;
        IsClosed = true;
    }

    /// <summary>
    /// Determines whether this interval covers the given restaurant-local day and time.
    /// </summary>
    public bool Covers(DayOfWeek dayOfWeek, TimeOnly localTime)
    {
        if (IsClosed || OpeningTime is not { } opening || ClosingTime is not { } closing)
        {
            return false;
        }

        if (!EndsNextDay)
        {
            return dayOfWeek == DayOfWeek && localTime >= opening && localTime < closing;
        }

        var nextDay = (DayOfWeek)(((int)DayOfWeek + 1) % 7);
        return (dayOfWeek == DayOfWeek && localTime >= opening)
            || (dayOfWeek == nextDay && localTime < closing);
    }
}
