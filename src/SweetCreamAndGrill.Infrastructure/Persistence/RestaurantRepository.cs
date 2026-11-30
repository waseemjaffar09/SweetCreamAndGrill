using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Authentication;
using SweetCreamAndGrill.Application.Features.Restaurant.DTOs;
using SweetCreamAndGrill.Application.Features.Restaurant.Services;
using SweetCreamAndGrill.Application.Features.Restaurant.Validators;
using SweetCreamAndGrill.Domain.Entities.Restaurants;
using Mapping = SweetCreamAndGrill.Infrastructure.Persistence.Configurations.ConfigurationExtensions;

namespace SweetCreamAndGrill.Infrastructure.Persistence;

internal sealed class RestaurantRepository(ApplicationDbContext db, IConfiguration config, ICurrentUserService actor, ILogger<RestaurantRepository> log) : IRestaurantRepository
{
    private Guid? Selected => config["Restaurant:Id"] is not { Length: > 0 } value ? null : Guid.TryParse(value, out var id) && id != Guid.Empty ? id : throw new ConflictException("Invalid restaurant selection.");
    public async Task<Restaurant> LocationAsync(bool tracking, CancellationToken ct)
    {
        var id = Selected;
        var q = tracking ? db.Restaurants : db.Restaurants.AsNoTracking();
        var matches = await q.Where(r => id == null || r.Id == id).Take(2).ToListAsync(ct);
        return matches.Count switch { 0 => throw new NotFoundException("Restaurant", id?.ToString() ?? "location"), 1 => matches[0], _ => throw new ConflictException("Configure Restaurant:Id to select a location.") };
    }
    public async Task<RestaurantState> StateAsync(bool tracking, CancellationToken ct)
    {
        var r = await LocationAsync(false, ct);
        var q = tracking ? db.RestaurantSettings : db.RestaurantSettings.AsNoTracking();
        var row = await q.Where(s => s.RestaurantId == r.Id).Select(s => new { Settings = s, Version = EF.Property<byte[]>(s, Mapping.RowVersion) }).SingleOrDefaultAsync(ct) ?? throw new NotFoundException("Restaurant settings", r.Id);
        return new(r, row.Settings, Convert.ToBase64String(row.Version));
    }
    public Task<WeeklyInterval[]> WeeklyAsync(Guid id, CancellationToken ct) => db.OpeningHours.AsNoTracking().Where(h => h.RestaurantId == id).OrderBy(h => h.DayOfWeek).ThenBy(h => h.OpeningTime).Select(h => new WeeklyInterval(h.DayOfWeek, h.OpeningTime, h.ClosingTime, h.IsClosed)).ToArrayAsync(ct);
    public Task<SpecialHourDto[]> SpecialAsync(Guid id, DateOnly? from, DateOnly? to, CancellationToken ct) => db.SpecialOpeningHours.AsNoTracking().Where(h => h.RestaurantId == id && (from == null || h.Date >= from) && (to == null || h.Date <= to)).OrderBy(h => h.Date).ThenBy(h => h.OpeningTime).Select(h => new SpecialHourDto(h.Id, h.Date, h.OpeningTime, h.ClosingTime, h.IsClosed, h.Description)).ToArrayAsync(ct);
    private void Audit(Guid id, string operation) => log.LogInformation("Restaurant {RestaurantId}: {Operation} by administrator {AdministratorId}", id, operation, actor.UserId);
    private async Task SaveChanges(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new ConflictException("Restaurant data changed. Reload and retry."); }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 } && e.Entries.Any(x => x.Entity is Restaurant or RestaurantSettings)) { throw new ConflictException("Restaurant or settings already exist."); }
    }
    public async Task SaveAsync(Guid id, string operation, CancellationToken ct)
    {
        await SaveChanges(ct);
        Audit(id, operation);
    }
    private Task LockLocation(Guid id, CancellationToken ct) => db.Database.ExecuteSqlInterpolatedAsync($"SELECT [Id] FROM [restaurant].[Restaurants] WITH (UPDLOCK,HOLDLOCK) WHERE [Id]={id}", ct);
    public async Task ReplaceWeeklyAsync(Guid id, OpeningHour[] rows, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockLocation(id, ct);
        await db.OpeningHours.Where(h => h.RestaurantId == id).ExecuteDeleteAsync(ct);
        db.OpeningHours.AddRange(rows);
        await SaveChanges(ct);
        await tx.CommitAsync(ct);
        Audit(id, "WeeklyHoursUpdated");
    }
    public async Task<Guid> ChangeSpecialAsync(Guid id, Guid? hourId, SpecialInterval? input, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockLocation(id, ct);
        var row = hourId == null ? null : await db.SpecialOpeningHours.SingleOrDefaultAsync(h => h.Id == hourId && h.RestaurantId == id, ct) ?? throw new NotFoundException("Special hours", hourId);
        if (input == null) db.SpecialOpeningHours.Remove(row!);
        else
        {
            var other = await SpecialAsync(id, input.Date, input.Date, ct);
            ScheduleRules.Special(input, other.Where(h => h.Id != hourId));
            if (row == null)
            {
                row = input.IsClosed ? SpecialOpeningHour.Closed(id, input.Date, input.Description) : SpecialOpeningHour.Open(id, input.Date, input.OpeningTime!.Value, input.ClosingTime!.Value, input.Description);
                db.SpecialOpeningHours.Add(row);
            }
            else
            {
                row.Reschedule(input.Date);
                if (input.IsClosed) row.MarkClosed(); else row.SetTimes(input.OpeningTime!.Value, input.ClosingTime!.Value);
                row.UpdateDescription(input.Description);
            }
        }
        await SaveChanges(ct);
        await tx.CommitAsync(ct);
        Audit(id, input == null ? "SpecialHoursDeleted" : hourId == null ? "SpecialHoursCreated" : "SpecialHoursUpdated");
        return row!.Id;
    }
    public async Task<Guid> ProvisionAsync(Restaurant location, RestaurantSettings settings, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var existing = await db.Restaurants.FromSqlRaw("SELECT * FROM [restaurant].[Restaurants] WITH (UPDLOCK,HOLDLOCK)").AsNoTracking().Select(r => new { r.Id, r.Slug }).ToListAsync(ct);
        var selected = Selected;
        var target = existing.SingleOrDefault(r => r.Slug == location.Slug);
        if (target != null && (selected == target.Id || (selected == null && existing.Count == 1)))
        {
            if (!await db.RestaurantSettings.AnyAsync(s => s.RestaurantId == target.Id, ct))
            {
                db.RestaurantSettings.Add(new RestaurantSettings(target.Id, settings.CreatedAtUtc));
                await SaveChanges(ct);
            }
            await tx.CommitAsync(ct);
            return target.Id;
        }
        if (selected != null || existing.Count != 0) throw new ConflictException("Provisioning cannot replace or duplicate an existing restaurant.");
        db.AddRange(location, settings);
        await SaveChanges(ct);
        await tx.CommitAsync(ct);
        Audit(location.Id, "Provisioned");
        return location.Id;
    }
}