using SweetCreamAndGrill.Domain.Common;
using SweetCreamAndGrill.Domain.Exceptions;

namespace SweetCreamAndGrill.Domain.Entities.Restaurants;

/// <summary>
/// Date-specific opening interval or closure in restaurant-local time.
/// Overrides regular <see cref="OpeningHour"/> records for the same date (applied by the Application layer).
/// </summary>
public sealed class SpecialOpeningHour : BaseEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private SpecialOpeningHour()
    {
    }
#pragma warning restore CS8618

    private SpecialOpeningHour(Guid restaurantId, DateOnly date, string? description)
    {
        RestaurantId = Guard.NotEmpty(restaurantId, "Restaurant");
        Date = date;
        Description = Guard.Optional(description);
    }

    public Guid RestaurantId { get; private set; }

    public DateOnly Date { get; private set; }

    public TimeOnly? OpeningTime { get; private set; }

    public TimeOnly? ClosingTime { get; private set; }

    public bool IsClosed { get; private set; }

    public string? Description { get; private set; }

    public bool EndsNextDay => !IsClosed && ClosingTime <= OpeningTime;

    public static SpecialOpeningHour Open(
        Guid restaurantId,
        DateOnly date,
        TimeOnly openingTime,
        TimeOnly closingTime,
        string? description = null)
    {
        var specialOpeningHour = new SpecialOpeningHour(restaurantId, date, description);
        specialOpeningHour.SetTimes(openingTime, closingTime);
        return specialOpeningHour;
    }

    public static SpecialOpeningHour Closed(Guid restaurantId, DateOnly date, string? description = null)
    {
        var specialOpeningHour = new SpecialOpeningHour(restaurantId, date, description);
        specialOpeningHour.MarkClosed();
        return specialOpeningHour;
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

    public void UpdateDescription(string? description) => Description = Guard.Optional(description);

    public void Reschedule(DateOnly date) => Date = date;

    public bool Covers(DateOnly localDate, TimeOnly localTime)
    {
        if (IsClosed || OpeningTime is not { } opening || ClosingTime is not { } closing)
        {
            return false;
        }

        if (!EndsNextDay)
        {
            return localDate == Date && localTime >= opening && localTime < closing;
        }

        return (localDate == Date && localTime >= opening)
            || (localDate == Date.AddDays(1) && localTime < closing);
    }
}
