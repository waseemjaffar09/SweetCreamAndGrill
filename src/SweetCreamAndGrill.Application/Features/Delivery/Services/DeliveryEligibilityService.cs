using SweetCreamAndGrill.Application.Features.Cart;
using SweetCreamAndGrill.Application.Features.Restaurant.Services;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Domain.ValueObjects;

namespace SweetCreamAndGrill.Application.Features.Delivery;

public sealed class DeliveryEligibilityService(IRestaurantRepository restaurant, IDeliveryResolver resolver, RestaurantAvailabilityService availability, TimeProvider clock)
{
    public async Task<CoverageResponse> CheckAsync(string? postcode,CancellationToken ct) =>
        (await EvaluateAsync(await restaurant.StateAsync(false,ct),postcode,null,ct)).Coverage;

    public async Task<DeliveryContext> EvaluateAsync(RestaurantState state,string? raw,DateTimeOffset? requested,CancellationToken ct)
    {
        var postcode = UkPostcode.Parse(raw);
        var zone = postcode == null ? new ZoneMatch(null,0,null,null,"InvalidPostcode") : await resolver.Resolve(state.Location.Id,postcode,ct);
        var issues = new List<CartIssue>();
        void Flag(string code,string message) => issues.Add(new("Delivery",code,message));
        if (zone.Reason != "Available") Flag(zone.Reason,zone.Reason switch {
            "InvalidPostcode" => "Enter a valid full UK postcode.", "OutsideDeliveryArea" => "We do not deliver to this postcode.", _ => "Delivery pricing is unavailable for this postcode." });
        if (!state.Location.IsActive) Flag("RestaurantInactive","The restaurant is unavailable.");
        if (!state.Settings.IsDeliveryEnabled) Flag("DeliveryDisabled","Delivery is disabled.");
        if (!state.Settings.IsAcceptingOrders) Flag("OrdersPaused","The restaurant is not accepting orders.");
        if (requested is {} time)
        {
            var decision = await availability.EvaluateScheduledAsync(time,OrderType.Delivery,ct);
            if (!decision.Available && decision.Reason is not ("RestaurantInactive" or "OrdersPaused" or "FulfillmentUnavailable"))
                Flag(decision.Reason == "SchedulingDisabled" ? "ScheduledOrderingDisabled" : "RequestedTimeUnavailable","Delivery is not available at the requested time.");
        }
        else if (!(await availability.NowAsync(ct)).IsOpenNow) Flag("RestaurantClosed","The restaurant is currently closed.");
        var first = issues.FirstOrDefault();
        var coverage = new CoverageResponse(postcode?.Full,postcode != null,zone.ZoneId.HasValue,first == null,zone.Charge?.ChargeAmount,Math.Max(state.Settings.MinimumOrderAmount,zone.Minimum),zone.Charge?.FreeDeliveryThreshold,zone.Minutes,first?.Code ?? "Available",first?.Message ?? "Delivery is available.");
        return new(coverage,zone,clock.GetUtcNow(),requested?.ToUniversalTime(),issues.ToArray());
    }
}