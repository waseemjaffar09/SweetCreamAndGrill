using System.ComponentModel.DataAnnotations;
using SweetCreamAndGrill.Domain.ValueObjects;
using SweetCreamAndGrill.Domain.Entities.Delivery;

namespace SweetCreamAndGrill.Application.Features.Delivery;

public sealed record ZoneInput([Required,MaxLength(200)] string Name,decimal MinimumOrderAmount,[Range(1,10080)] int EstimatedDeliveryMinutes);
public sealed record ZoneDto(Guid Id,string Name,decimal MinimumOrderAmount,int EstimatedDeliveryMinutes,bool IsActive,DateTimeOffset CreatedAtUtc,DateTimeOffset UpdatedAtUtc);
public sealed record PatternInput(CoverageType MatchType,[Required,MaxLength(32)] string PostcodePattern,bool IsActive = true);
public sealed record PatternDto(Guid Id,string PostcodePattern,bool IsActive) { public CoverageType MatchType => UkPostcode.TypeOf(PostcodePattern); }
public sealed record ChargeInput(decimal ChargeAmount,decimal? FreeDeliveryThreshold,bool IsActive = true);
public sealed record ChargeDto(Guid Id,decimal ChargeAmount,decimal? FreeDeliveryThreshold,bool IsActive);
public interface IDeliveryZones
{
    Task<ZoneDto[]> Zones(Guid? id,CancellationToken ct);
    Task<Guid> SaveZone(Guid? id,ZoneInput input,DateTimeOffset? revision,CancellationToken ct);
    Task ZoneStatus(Guid id,bool active,CancellationToken ct);
    Task<PatternDto[]> Patterns(Guid zone,CancellationToken ct);
    Task<Guid> EditPattern(Guid zone,Guid? id,PatternInput? input,CancellationToken ct);
    Task ReplacePatterns(Guid zone,PatternInput[] inputs,CancellationToken ct);
    Task<ChargeDto[]> Charges(Guid zone,CancellationToken ct);
    Task SaveCharge(Guid zone,ChargeInput input,CancellationToken ct);
}
public sealed record ZoneMatch(Guid? ZoneId,decimal Minimum,int? Minutes,DeliveryCharge? Charge,string Reason);
public interface IDeliveryResolver { Task<ZoneMatch> Resolve(Guid restaurantId,UkPostcode postcode,CancellationToken ct); }
public sealed record CoverageResponse(string? NormalizedPostcode,bool IsValidPostcodeFormat,bool IsWithinDeliveryArea,bool IsDeliveryCurrentlyAvailable,decimal? ConfiguredDeliveryCharge,decimal MinimumOrderAmount,decimal? FreeDeliveryThreshold,int? EstimatedDeliveryMinutes,string AvailabilityReason,string CustomerMessage);
public sealed record DeliveryContext(CoverageResponse Coverage,ZoneMatch Zone,DateTimeOffset Now,DateTimeOffset? Requested,Cart.CartIssue[] Issues);
public sealed record PostcodeRequest([MaxLength(32)] string? Postcode);
public sealed record DeliveryQuoteRequest([MaxLength(32)] string? Postcode,DateTimeOffset? RequestedFulfillmentAtUtc);
