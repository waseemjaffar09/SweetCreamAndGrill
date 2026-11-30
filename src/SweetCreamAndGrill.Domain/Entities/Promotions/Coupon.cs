using SweetCreamAndGrill.Domain.Common;
using SweetCreamAndGrill.Domain.Exceptions;

namespace SweetCreamAndGrill.Domain.Entities.Promotions;

/// <summary>
/// Promotional code linked to an <see cref="Offer"/>. Codes are stored normalised (trimmed, upper case).
/// Concurrent usage increments must be protected by concurrency control in the persistence layer.
/// </summary>
public sealed class Coupon : AuditableEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private Coupon()
    {
    }
#pragma warning restore CS8618

    public Coupon(Guid offerId, string code, DateTimeOffset createdAtUtc, int? maximumUsageCount = null)
        : base(createdAtUtc)
    {
        OfferId = Guard.NotEmpty(offerId, "Offer");
        Code = NormalizeCode(code);
        SetMaximumUsageCount(maximumUsageCount);
        IsActive = true;
    }

    public Guid OfferId { get; private set; }

    public string Code { get; private set; }

    public int? MaximumUsageCount { get; private set; }

    public int UsageCount { get; private set; }

    public bool IsActive { get; private set; }

    public int ReservedCount { get; private set; }
    public bool HasRemainingUses => MaximumUsageCount is null || (long)UsageCount + ReservedCount < MaximumUsageCount;
    public void Reserve(DateTimeOffset now) { if (!CanBeUsed) throw new DomainException("Coupon capacity unavailable."); ReservedCount++; MarkUpdated(now); }
    public void ResolveReservation(bool redeem,DateTimeOffset now) { if (ReservedCount <= 0) throw new DomainException("Coupon reservation unavailable."); ReservedCount--; if (redeem) UsageCount++; MarkUpdated(now); }

    public bool CanBeUsed => IsActive && HasRemainingUses;

    public static string NormalizeCode(string code) =>
        Guard.Required(code, "Coupon code").ToUpperInvariant();

    public void RecordUsage(DateTimeOffset usedAtUtc)
    {
        if (!IsActive)
        {
            throw new DomainException("Coupon is not active.");
        }

        if (!HasRemainingUses)
        {
            throw new DomainException("Coupon usage limit has been reached.");
        }

        UsageCount++;
        MarkUpdated(usedAtUtc);
    }

    public void UpdateMaximumUsageCount(int? maximumUsageCount, DateTimeOffset updatedAtUtc)
    {
        SetMaximumUsageCount(maximumUsageCount);
        MarkUpdated(updatedAtUtc);
    }

    public void UpdateCode(string code, DateTimeOffset updatedAtUtc)
    {
        Code = NormalizeCode(code);
        MarkUpdated(updatedAtUtc);
    }

    public void Activate(DateTimeOffset updatedAtUtc)
    {
        IsActive = true;
        MarkUpdated(updatedAtUtc);
    }

    public void Deactivate(DateTimeOffset updatedAtUtc)
    {
        IsActive = false;
        MarkUpdated(updatedAtUtc);
    }

    private void SetMaximumUsageCount(int? maximumUsageCount)
    {
        if (maximumUsageCount is { } maximum)
        {
            if (maximum <= 0)
            {
                throw new DomainException("Maximum usage count must be greater than zero.");
            }

            if (maximum < (long)UsageCount + ReservedCount)
            {
                throw new DomainException("Maximum usage count cannot be lower than the current usage count.");
            }
        }

        MaximumUsageCount = maximumUsageCount;
    }
}
