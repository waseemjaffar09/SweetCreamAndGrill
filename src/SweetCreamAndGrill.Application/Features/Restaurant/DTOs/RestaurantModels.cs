using System.ComponentModel.DataAnnotations;
using SweetCreamAndGrill.Domain.ValueObjects;

namespace SweetCreamAndGrill.Application.Features.Restaurant.DTOs;

public sealed record AddressDto([Required, MaxLength(200)] string AddressLine1, [MaxLength(200)] string? AddressLine2,
    [Required, MaxLength(100)] string City, [MaxLength(100)] string? County, [Required, MaxLength(20)] string Postcode,
    [Required, RegularExpression("[A-Za-z]{2}")] string CountryCode)
{
    internal Address Value() => new(AddressLine1, AddressLine2, City, County, Postcode, CountryCode);
    internal static AddressDto? From(Address? a) => a == null ? null : new(a.AddressLine1, a.AddressLine2, a.City, a.County, a.Postcode, a.CountryCode);
}
public sealed record UpdateRestaurantRequest([Required, MaxLength(200)] string Name, [Required, MaxLength(200), RegularExpression("[a-z0-9]+(-[a-z0-9]+)*")] string Slug,
    [MaxLength(4000)] string? Description, [EmailAddress, MaxLength(254)] string? Email, [MaxLength(30)] string? PhoneNumber,
    [Required] AddressDto Address, [MaxLength(2048)] string? LogoUrl, [MaxLength(2048)] string? BannerImageUrl, bool IsActive);
public sealed record RestaurantResponse(Guid Id, string Name, string Slug, string? Description, string? Email, string? PhoneNumber, AddressDto? Address, string? LogoUrl, string? BannerImageUrl, bool IsActive);
public sealed record SettingsValues([Required, MaxLength(3)] string CurrencyCode, [Required, MaxLength(100)] string TimeZoneId, bool IsDeliveryEnabled, bool IsCollectionEnabled,
    bool IsScheduledOrderingEnabled, bool IsGuestCheckoutEnabled, bool IsOnlinePaymentEnabled, bool IsCashPaymentEnabled, decimal MinimumOrderAmount,
    int EstimatedPreparationMinutes, int MaximumScheduledOrderDays, bool IsAcceptingOrders, [MaxLength(500)] string? TemporaryClosureMessage);
public sealed record RestaurantSettingsDto([Required] string Version, [Required] SettingsValues Settings);
public sealed record OrderAcceptanceRequest([Required] string Version, bool IsAcceptingOrders, [MaxLength(500)] string? TemporaryClosureMessage);
public sealed record WeeklyInterval(DayOfWeek DayOfWeek, TimeOnly? OpeningTime, TimeOnly? ClosingTime, bool IsClosed);
public sealed record WeeklyRequest([Required, MaxLength(256)] WeeklyInterval[] Hours);
public sealed record SpecialInterval(DateOnly Date, TimeOnly? OpeningTime, TimeOnly? ClosingTime, bool IsClosed, [MaxLength(500)] string? Description);
public sealed record SpecialHourDto(Guid Id, DateOnly Date, TimeOnly? OpeningTime, TimeOnly? ClosingTime, bool IsClosed, string? Description);
public sealed record ScheduleDto(WeeklyInterval[] Weekly, SpecialHourDto[] Special);
public sealed record AvailabilityDto(Guid RestaurantId, bool IsOpenNow, bool IsAcceptingOrders, bool CanOrderNow, bool IsDeliveryAvailable,
    bool IsCollectionAvailable, bool IsScheduledOrderingAvailable, DateTimeOffset CurrentLocalTime, string TimeZoneId, DateTimeOffset? NextOpeningAtUtc,
    DateTimeOffset? CurrentClosingAtUtc, int EstimatedPreparationMinutes, decimal MinimumOrderAmount, string AvailabilityReason, string CustomerMessage);
public sealed record FulfillmentDecision(bool Available, string Reason);