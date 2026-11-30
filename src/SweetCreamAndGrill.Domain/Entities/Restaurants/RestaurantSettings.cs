using SweetCreamAndGrill.Domain.Common;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Domain.Exceptions;

namespace SweetCreamAndGrill.Domain.Entities.Restaurants;

/// <summary>
/// Configurable business settings for a restaurant. Values are data, never hardcoded in business logic.
/// </summary>
public sealed class RestaurantSettings : AuditableEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private RestaurantSettings()
    {
    }
#pragma warning restore CS8618

    public const string DefaultCurrencyCode = "GBP";
    public const string DefaultTimeZoneId = "Europe/London";

    public RestaurantSettings(
        Guid restaurantId,
        DateTimeOffset createdAtUtc,
        string currencyCode = DefaultCurrencyCode,
        string timeZoneId = DefaultTimeZoneId)
        : base(createdAtUtc)
    {
        RestaurantId = Guard.NotEmpty(restaurantId, "Restaurant");
        CurrencyCode = Guard.CurrencyCode(currencyCode);
        TimeZoneId = Guard.Required(timeZoneId, "Time zone");
        IsDeliveryEnabled = true;
        IsCollectionEnabled = true;
        IsGuestCheckoutEnabled = true;
        IsOnlinePaymentEnabled = true;

        // Ordering must be explicitly opened once the restaurant has been configured.
        IsAcceptingOrders = false;
    }

    public Guid RestaurantId { get; private set; }

    public string CurrencyCode { get; private set; }

    public string TimeZoneId { get; private set; }

    public bool IsDeliveryEnabled { get; private set; }

    public bool IsCollectionEnabled { get; private set; }

    public bool IsScheduledOrderingEnabled { get; private set; }

    public bool IsGuestCheckoutEnabled { get; private set; }

    public bool IsOnlinePaymentEnabled { get; private set; }

    public bool IsCashPaymentEnabled { get; private set; }

    public decimal MinimumOrderAmount { get; private set; }

    public int EstimatedPreparationMinutes { get; private set; }

    public int MaximumScheduledOrderDays { get; private set; }

    public bool IsAcceptingOrders { get; private set; }

    public string? TemporaryClosureMessage { get; private set; }

    public bool IsOrderTypeEnabled(OrderType orderType) => orderType switch
    {
        OrderType.Delivery => IsDeliveryEnabled,
        OrderType.Collection => IsCollectionEnabled,
        _ => false
    };

    public void UpdateLocalization(string currencyCode, string timeZoneId, DateTimeOffset updatedAtUtc)
    {
        CurrencyCode = Guard.CurrencyCode(currencyCode);
        TimeZoneId = Guard.Required(timeZoneId, "Time zone");
        MarkUpdated(updatedAtUtc);
    }

    public void ConfigureOrderTypes(bool isDeliveryEnabled, bool isCollectionEnabled, DateTimeOffset updatedAtUtc)
    {
        if (!isDeliveryEnabled && !isCollectionEnabled)
        {
            throw new DomainException("At least one order type must be enabled.");
        }

        IsDeliveryEnabled = isDeliveryEnabled;
        IsCollectionEnabled = isCollectionEnabled;
        MarkUpdated(updatedAtUtc);
    }

    public void DisableFulfillment(DateTimeOffset updatedAtUtc)
    {
        IsDeliveryEnabled = false;
        IsCollectionEnabled = false;
        MarkUpdated(updatedAtUtc);
    }

    public void ConfigurePaymentMethods(bool isOnlinePaymentEnabled, bool isCashPaymentEnabled, DateTimeOffset updatedAtUtc)
    {
        if (!isOnlinePaymentEnabled && !isCashPaymentEnabled)
        {
            throw new DomainException("At least one payment method must be enabled.");
        }

        IsOnlinePaymentEnabled = isOnlinePaymentEnabled;
        IsCashPaymentEnabled = isCashPaymentEnabled;
        MarkUpdated(updatedAtUtc);
    }

    public void ConfigureScheduledOrdering(bool isEnabled, int maximumScheduledOrderDays, DateTimeOffset updatedAtUtc)
    {
        Guard.NotNegative(maximumScheduledOrderDays, "Maximum scheduled order days");

        if (isEnabled && maximumScheduledOrderDays == 0)
        {
            throw new DomainException("Scheduled ordering requires at least one day of scheduling.");
        }

        IsScheduledOrderingEnabled = isEnabled;
        MaximumScheduledOrderDays = maximumScheduledOrderDays;
        MarkUpdated(updatedAtUtc);
    }

    public void SetGuestCheckout(bool isEnabled, DateTimeOffset updatedAtUtc)
    {
        IsGuestCheckoutEnabled = isEnabled;
        MarkUpdated(updatedAtUtc);
    }

    public void UpdateMinimumOrderAmount(decimal amount, DateTimeOffset updatedAtUtc)
    {
        MinimumOrderAmount = Guard.NotNegativeAmount(amount, "Minimum order amount");
        MarkUpdated(updatedAtUtc);
    }

    public void UpdateEstimatedPreparationTime(int minutes, DateTimeOffset updatedAtUtc)
    {
        EstimatedPreparationMinutes = Guard.NotNegative(minutes, "Estimated preparation minutes");
        MarkUpdated(updatedAtUtc);
    }

    public void StartAcceptingOrders(DateTimeOffset updatedAtUtc)
    {
        IsAcceptingOrders = true;
        TemporaryClosureMessage = null;
        MarkUpdated(updatedAtUtc);
    }

    public void StopAcceptingOrders(string? temporaryClosureMessage, DateTimeOffset updatedAtUtc)
    {
        IsAcceptingOrders = false;
        TemporaryClosureMessage = Guard.Optional(temporaryClosureMessage);
        MarkUpdated(updatedAtUtc);
    }
}
