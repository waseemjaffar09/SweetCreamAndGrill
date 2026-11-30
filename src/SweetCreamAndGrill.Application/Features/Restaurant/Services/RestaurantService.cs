using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Restaurant.DTOs;
using SweetCreamAndGrill.Application.Features.Restaurant.Validators;
using SweetCreamAndGrill.Domain.Entities.Restaurants;
using Location = SweetCreamAndGrill.Domain.Entities.Restaurants.Restaurant;

namespace SweetCreamAndGrill.Application.Features.Restaurant.Services;

public sealed class RestaurantService(IRestaurantRepository repo, TimeProvider clock, RestaurantLimits limits)
{
    private static RestaurantResponse Map(Location r) => new(r.Id, r.Name, r.Slug, r.Description, r.Email, r.PhoneNumber, AddressDto.From(r.Address), r.LogoUrl, r.BannerImageUrl, r.IsActive);
    public async Task<RestaurantResponse> InfoAsync(CancellationToken ct) => Map(await repo.LocationAsync(false, ct));
    private static void Branding(UpdateRestaurantRequest r, Location? existing = null)
    {
        foreach (var (url,previous) in new[] { (r.LogoUrl,existing?.LogoUrl), (r.BannerImageUrl,existing?.BannerImageUrl) })
            if (url != previous && url != null && (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme != Uri.UriSchemeHttps || u.UserInfo.Length != 0 || url.Any(char.IsControl)))
                throw ScheduleRules.Invalid("branding", "Supply an absolute HTTPS image URL without credentials.");
    }
    public async Task<Guid> ProvisionAsync(UpdateRestaurantRequest input, CancellationToken ct)
    {
        Branding(input);
        var now = clock.GetUtcNow();
        var r = new Location(input.Name, input.Slug, now, input.Description, input.Email, input.PhoneNumber, input.Address.Value());
        r.UpdateBranding(input.LogoUrl, input.BannerImageUrl, now);
        if (!input.IsActive) r.Deactivate(now);
        return await repo.ProvisionAsync(r, new RestaurantSettings(r.Id, now), ct);
    }
    public async Task UpdateAsync(UpdateRestaurantRequest input, CancellationToken ct)
    {
        var r = await repo.LocationAsync(true, ct);
        Branding(input,r);
        var now = clock.GetUtcNow();
        r.UpdateDetails(input.Name, input.Slug, input.Description, input.Email, input.PhoneNumber, input.Address.Value(), now);
        r.UpdateBranding(input.LogoUrl, input.BannerImageUrl, now);
        if (input.IsActive) r.Activate(now); else r.Deactivate(now);
        await repo.SaveAsync(r.Id, "InformationUpdated", ct);
    }
    public async Task<RestaurantSettingsDto> SettingsAsync(CancellationToken ct)
    {
        var state = await repo.StateAsync(false, ct);
        var s = state.Settings;
        return new(state.Version, new(s.CurrencyCode, s.TimeZoneId, s.IsDeliveryEnabled, s.IsCollectionEnabled, s.IsScheduledOrderingEnabled,
            s.IsGuestCheckoutEnabled, s.IsOnlinePaymentEnabled, s.IsCashPaymentEnabled, s.MinimumOrderAmount, s.EstimatedPreparationMinutes,
            s.MaximumScheduledOrderDays, s.IsAcceptingOrders, s.TemporaryClosureMessage));
    }
    private async Task<RestaurantSettings> Editable(string version, CancellationToken ct)
    {
        var state = await repo.StateAsync(true, ct);
        if (state.Version != version) throw new ConflictException("Restaurant settings have changed.");
        return state.Settings;
    }
    public async Task UpdateSettingsAsync(RestaurantSettingsDto request, CancellationToken ct)
    {
        var input = request.Settings;
        if (input.CurrencyCode != RestaurantSettings.DefaultCurrencyCode) throw ScheduleRules.Invalid("currencyCode", "Only GBP is supported.");
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(input.TimeZoneId, out _)) throw ScheduleRules.Invalid("timeZoneId", "Unknown time zone.");
        if (input.EstimatedPreparationMinutes < 1 || input.EstimatedPreparationMinutes > limits.MaxPreparationMinutes) throw ScheduleRules.Invalid("estimatedPreparationMinutes", $"Use 1 to {limits.MaxPreparationMinutes} minutes.");
        if (input.MinimumOrderAmount < 0 || input.MinimumOrderAmount >= 10000000000000000m || decimal.Round(input.MinimumOrderAmount, 2) != input.MinimumOrderAmount) throw ScheduleRules.Invalid("minimumOrderAmount", "Supply a non-negative GBP amount with at most two decimal places.");
        var s = await Editable(request.Version, ct);
        var now = clock.GetUtcNow();
        s.UpdateLocalization(input.CurrencyCode, input.TimeZoneId, now);
        if (!input.IsDeliveryEnabled && !input.IsCollectionEnabled) s.DisableFulfillment(now); else s.ConfigureOrderTypes(input.IsDeliveryEnabled, input.IsCollectionEnabled, now);
        s.ConfigureScheduledOrdering(input.IsScheduledOrderingEnabled, input.MaximumScheduledOrderDays, now);
        s.ConfigurePaymentMethods(input.IsOnlinePaymentEnabled, input.IsCashPaymentEnabled, now);
        s.SetGuestCheckout(input.IsGuestCheckoutEnabled, now);
        s.UpdateMinimumOrderAmount(input.MinimumOrderAmount, now);
        s.UpdateEstimatedPreparationTime(input.EstimatedPreparationMinutes, now);
        SetAcceptance(s, input.IsAcceptingOrders, input.TemporaryClosureMessage, now);
        await repo.SaveAsync(s.RestaurantId, input.IsAcceptingOrders ? "SettingsUpdated.Accepting" : "SettingsUpdated.Paused", ct);
    }
    private static void SetAcceptance(RestaurantSettings s, bool accept, string? message, DateTimeOffset now)
    {
        if (!accept) { s.StopAcceptingOrders(message, now); return; }
        if (s.EstimatedPreparationMinutes <= 0) throw ScheduleRules.Invalid("settings", "Configure preparation time before accepting orders.");
        s.StartAcceptingOrders(now);
    }
    public async Task AcceptanceAsync(OrderAcceptanceRequest input, CancellationToken ct)
    {
        var s = await Editable(input.Version, ct);
        SetAcceptance(s, input.IsAcceptingOrders, input.TemporaryClosureMessage, clock.GetUtcNow());
        await repo.SaveAsync(s.RestaurantId, input.IsAcceptingOrders ? "AcceptanceEnabled" : "AcceptanceDisabled", ct);
    }
    public async Task<WeeklyInterval[]> WeeklyAsync(CancellationToken ct) => await repo.WeeklyAsync((await repo.LocationAsync(false, ct)).Id, ct);
    public async Task WeeklyAsync(WeeklyRequest request, CancellationToken ct)
    {
        ScheduleRules.Weekly(request.Hours);
        var id = (await repo.LocationAsync(false, ct)).Id;
        var rows = request.Hours.Select(r => r.IsClosed ? OpeningHour.Closed(id, r.DayOfWeek) : OpeningHour.Open(id, r.DayOfWeek, r.OpeningTime!.Value, r.ClosingTime!.Value)).ToArray();
        await repo.ReplaceWeeklyAsync(id, rows, ct);
    }
    public async Task<SpecialHourDto[]> SpecialAsync(DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        if (from > to) throw ScheduleRules.Invalid("from", "Start date must not follow end date.");
        return await repo.SpecialAsync((await repo.LocationAsync(false, ct)).Id, from, to, ct);
    }
    public async Task<Guid> SpecialAsync(Guid? hourId, SpecialInterval? input, CancellationToken ct) => await repo.ChangeSpecialAsync((await repo.LocationAsync(false, ct)).Id, hourId, input, ct);
    public async Task<ScheduleDto> PublicHoursAsync(CancellationToken ct)
    {
        var state = await repo.StateAsync(false, ct);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById(state.Settings.TimeZoneId)).DateTime);
        return new(await repo.WeeklyAsync(state.Location.Id, ct), await repo.SpecialAsync(state.Location.Id, today.AddDays(-1), null, ct));
    }
}