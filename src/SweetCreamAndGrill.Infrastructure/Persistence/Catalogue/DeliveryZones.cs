using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Delivery;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Domain.Entities.Delivery;
using SweetCreamAndGrill.Domain.ValueObjects;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Catalogue;

internal sealed partial class CatalogueService : IDeliveryZones, IDeliveryResolver
{
    private async Task<DeliveryZone> Zone(Guid restaurantId,Guid id,CancellationToken ct) => await db.DeliveryZones.SingleOrDefaultAsync(z => z.RestaurantId == restaurantId && z.Id == id,ct) ?? throw new NotFoundException("Delivery zone",id);
    public async Task<ZoneDto[]> Zones(Guid? id,CancellationToken ct)
    {
        var r = await Location(ct);
        return await db.DeliveryZones.AsNoTracking().Where(z => z.RestaurantId == r && (id == null || z.Id == id)).OrderBy(z => z.Name).ThenBy(z => z.Id).Select(z => new ZoneDto(z.Id,z.Name,z.MinimumOrderAmount,z.EstimatedDeliveryMinutes,z.IsActive,z.CreatedAtUtc,z.UpdatedAtUtc)).ToArrayAsync(ct);
    }
    public Task<Guid> SaveZone(Guid? id,ZoneInput x,DateTimeOffset? revision,CancellationToken ct) => Write("DeliveryZoneSaved",async r =>
    {
        CatalogueRules.Price(x.MinimumOrderAmount);
        if (x.EstimatedDeliveryMinutes is <= 0 or > 10080) throw CatalogueRules.Invalid("estimatedDeliveryMinutes","Supply a positive delivery duration of at most one week.");
        var now = clock.GetUtcNow();
        if (id == null) { var added = new DeliveryZone(r,x.Name,x.MinimumOrderAmount,x.EstimatedDeliveryMinutes,now); db.DeliveryZones.Add(added); return added.Id; }
        var z = await Zone(r,id.Value,ct); Revision(z.UpdatedAtUtc,revision); z.Update(x.Name,x.MinimumOrderAmount,x.EstimatedDeliveryMinutes,now); return z.Id;
    },ct);
    private async Task CheckCoverage(Guid r,Guid zone,string[] patterns,CancellationToken ct)
    {
        if (await (from p in db.DeliveryZonePostcodes join z in db.DeliveryZones on p.DeliveryZoneId equals z.Id where z.RestaurantId == r && z.Id != zone && z.IsActive && p.IsActive && patterns.Contains(p.PostcodePattern) select p.Id).AnyAsync(ct))
        {
            log.LogWarning("Conflicting coverage update for zone {ZoneId} in restaurant {RestaurantId} by {UserId}",zone,r,actor.UserId);
            throw new ConflictException("Equivalent active coverage exists in another zone.");
        }
    }
    public Task ZoneStatus(Guid id,bool active,CancellationToken ct) => Write("DeliveryZoneStatusChanged",async r =>
    {
        var z = await Zone(r,id,ct);
        if (active) { var patterns = await db.DeliveryZonePostcodes.Where(p => p.DeliveryZoneId == id && p.IsActive).Select(p => p.PostcodePattern).ToArrayAsync(ct); await CheckCoverage(r,id,patterns,ct); z.Activate(clock.GetUtcNow()); } else z.Deactivate(clock.GetUtcNow());
        return id;
    },ct);
    private static string Canonical(PatternInput p) => UkPostcode.Normalize(p.PostcodePattern,p.MatchType) ?? throw CatalogueRules.Invalid("postcodePattern","Invalid UK postcode pattern for the selected match type.");
    public async Task<PatternDto[]> Patterns(Guid zone,CancellationToken ct)
    {
        await Zone(await Location(ct),zone,ct);
        return await db.DeliveryZonePostcodes.AsNoTracking().Where(p => p.DeliveryZoneId == zone).OrderBy(p => p.PostcodePattern).Select(p => new PatternDto(p.Id,p.PostcodePattern,p.IsActive)).ToArrayAsync(ct);
    }
    public Task<Guid> EditPattern(Guid zone,Guid? id,PatternInput? x,CancellationToken ct) => Write("DeliveryCoverageChanged",async r =>
    {
        var z = await Zone(r,zone,ct); var q = db.DeliveryZonePostcodes.Where(p => p.DeliveryZoneId == zone);
        var p = id.HasValue ? await q.SingleOrDefaultAsync(p => p.Id == id,ct) ?? throw new NotFoundException("Coverage",id) : null;
        if (x == null) { db.Remove(p!); return zone; }
        var pattern = Canonical(x);
        if (await q.AnyAsync(p => p.PostcodePattern == pattern && p.Id != id,ct)) throw new ConflictException("Duplicate coverage.");
        if (x.IsActive && z.IsActive) await CheckCoverage(r,zone,[pattern],ct);
        if (p == null) { p = new(zone,pattern); db.Add(p); } else p.UpdatePattern(pattern);
        if (x.IsActive) p.Activate(); else p.Deactivate(); return p.Id;
    },ct);
    public Task ReplacePatterns(Guid zone,PatternInput[] inputs,CancellationToken ct) => Write("DeliveryCoverageReplaced",async r =>
    {
        var z = await Zone(r,zone,ct);
        if (inputs.Any(x => x == null)) throw CatalogueRules.Invalid("postcodes","Missing coverage entry.");
        var rows = inputs.Select(x => (Pattern:Canonical(x),x.IsActive)).ToArray();
        if (rows.Select(x => x.Pattern).Distinct().Count() != rows.Length) throw new ConflictException("Duplicate coverage.");
        if (z.IsActive) await CheckCoverage(r,zone,rows.Where(x => x.IsActive).Select(x => x.Pattern).ToArray(),ct);
        await db.DeliveryZonePostcodes.Where(p => p.DeliveryZoneId == zone).ExecuteDeleteAsync(ct);
        foreach (var x in rows) { var p = new DeliveryZonePostcode(zone,x.Pattern); if (!x.IsActive) p.Deactivate(); db.Add(p); } return zone;
    },ct);
    public async Task<ChargeDto[]> Charges(Guid zone,CancellationToken ct)
    {
        await Zone(await Location(ct),zone,ct);
        return await db.DeliveryCharges.AsNoTracking().Where(c => c.DeliveryZoneId == zone).OrderByDescending(c => c.IsActive).ThenBy(c => c.Id).Select(c => new ChargeDto(c.Id,c.ChargeAmount,c.FreeDeliveryThreshold,c.IsActive)).ToArrayAsync(ct);
    }
    public Task SaveCharge(Guid zone,ChargeInput x,CancellationToken ct) => Write("DeliveryChargeAndThresholdUpdated",async r =>
    {
        await Zone(r,zone,ct); CatalogueRules.Price(x.ChargeAmount); if (x.FreeDeliveryThreshold.HasValue) CatalogueRules.Price(x.FreeDeliveryThreshold.Value);
        var rows = await db.DeliveryCharges.Where(c => c.DeliveryZoneId == zone).OrderByDescending(c => c.IsActive).ThenBy(c => c.Id).ToArrayAsync(ct);
        var charge = rows.FirstOrDefault(); if (charge == null) { charge = new(zone,x.ChargeAmount,x.FreeDeliveryThreshold); db.Add(charge); } else charge.Update(x.ChargeAmount,x.FreeDeliveryThreshold);
        foreach (var old in rows.Skip(1)) old.Deactivate(); if (x.IsActive) charge.Activate(); else charge.Deactivate(); return zone;
    },ct);
    public async Task<ZoneMatch> Resolve(Guid restaurantId,UkPostcode postcode,CancellationToken ct)
    {
        string[] keys = [postcode.Full,postcode.Sector,postcode.District,postcode.Area];
        var candidates = await (from p in db.DeliveryZonePostcodes.AsNoTracking() join z in db.DeliveryZones on p.DeliveryZoneId equals z.Id where z.RestaurantId == restaurantId && z.IsActive && p.IsActive && keys.Contains(p.PostcodePattern) select new {p.PostcodePattern,z.Id,z.MinimumOrderAmount,z.EstimatedDeliveryMinutes}).ToArrayAsync(ct);
        foreach (var key in keys)
        {
            var matches = candidates.Where(c => c.PostcodePattern == key).ToArray(); if (matches.Length == 0) continue;
            if (matches.Length != 1) { log.LogWarning("Conflicting delivery coverage for restaurant {RestaurantId}",restaurantId); return new(null,0,null,null,"DeliveryCoverageConflict"); }
            var z = matches[0]; var charges = await db.DeliveryCharges.AsNoTracking().Where(c => c.DeliveryZoneId == z.Id && c.IsActive).Take(2).ToArrayAsync(ct);
            if (charges.Length > 1) log.LogWarning("Multiple active delivery charges for zone {ZoneId} in restaurant {RestaurantId}",z.Id,restaurantId);
            return new(z.Id,z.MinimumOrderAmount,z.EstimatedDeliveryMinutes,charges.Length == 1 ? charges[0] : null,charges.Length == 1 && z.EstimatedDeliveryMinutes > 0 ? "Available" : "DeliveryConfigurationUnavailable");
        }
        return new(null,0,null,null,"OutsideDeliveryArea");
    }
}