using SweetCreamAndGrill.Application.Features.Restaurant.DTOs;
using SweetCreamAndGrill.Domain.Entities.Restaurants;
using Location = SweetCreamAndGrill.Domain.Entities.Restaurants.Restaurant;

namespace SweetCreamAndGrill.Application.Features.Restaurant.Services;

public sealed record RestaurantLimits(int MaxPreparationMinutes);
public sealed record RestaurantState(Location Location, RestaurantSettings Settings, string Version);
public interface IRestaurantRepository
{
    Task<Location> LocationAsync(bool tracking, CancellationToken ct);
    Task<RestaurantState> StateAsync(bool tracking, CancellationToken ct);
    Task<WeeklyInterval[]> WeeklyAsync(Guid id, CancellationToken ct);
    Task<SpecialHourDto[]> SpecialAsync(Guid id, DateOnly? from, DateOnly? to, CancellationToken ct);
    Task ReplaceWeeklyAsync(Guid id, OpeningHour[] rows, CancellationToken ct);
    Task<Guid> ChangeSpecialAsync(Guid id, Guid? hourId, SpecialInterval? input, CancellationToken ct);
    Task SaveAsync(Guid id, string operation, CancellationToken ct);
    Task<Guid> ProvisionAsync(Location location, RestaurantSettings settings, CancellationToken ct);
}