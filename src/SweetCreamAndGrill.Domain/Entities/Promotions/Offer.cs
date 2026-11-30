using System.Diagnostics.CodeAnalysis;
using SweetCreamAndGrill.Domain.Common;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Domain.Exceptions;
using SweetCreamAndGrill.Domain.ValueObjects;

namespace SweetCreamAndGrill.Domain.Entities.Promotions;

/// <summary>
/// Promotional offer supporting percentage and fixed-amount discounts.
/// A complete promotional pricing engine (eligibility, stacking, combos) is a later step.
/// </summary>
public sealed class Offer : AuditableEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private Offer()
    {
    }
#pragma warning restore CS8618

    public Offer(
        Guid restaurantId,
        string name,
        OfferType offerType,
        DiscountType discountType,
        decimal discountValue,
        decimal minimumOrderAmount,
        DateTimeOffset startsAtUtc,
        DateTimeOffset? endsAtUtc,
        DateTimeOffset createdAtUtc,
        string? description = null)
        : base(createdAtUtc)
    {
        RestaurantId = Guard.NotEmpty(restaurantId, "Restaurant");
        OfferType = Guard.DefinedEnum(offerType, "Offer type");
        SetDetails(name, description);
        SetDiscount(discountType, discountValue);
        MinimumOrderAmount = Guard.NotNegativeAmount(minimumOrderAmount, "Minimum order amount");
        SetSchedule(startsAtUtc, endsAtUtc);
        IsActive = true;
    }

    public Guid RestaurantId { get; private set; }

    public string Name { get; private set; }

    public string? Description { get; private set; }

    public OfferType OfferType { get; private set; }

    public DiscountType DiscountType { get; private set; }

    public decimal DiscountValue { get; private set; }

    public decimal MinimumOrderAmount { get; private set; }

    public DateTimeOffset StartsAtUtc { get; private set; }

    public DateTimeOffset? EndsAtUtc { get; private set; }

    public bool IsActive { get; private set; }
    public bool IsAutomatic { get; private set; }
    public bool IsPublic { get; private set; }
    public void ConfigureActivation(OfferType type,bool automatic,bool isPublic,DateTimeOffset now)
    {
        OfferType = Guard.DefinedEnum(type,"Offer type"); IsAutomatic = automatic; IsPublic = isPublic; MarkUpdated(now);
    }

    public static void ValidateDiscount(DiscountType discountType, decimal discountValue)
    {
        Guard.DefinedEnum(discountType, "Discount type");

        if (discountType == DiscountType.Percentage && (discountValue < 0 || discountValue > 100))
        {
            throw new DomainException("Percentage discounts must be between 0 and 100.");
        }

        if (discountType == DiscountType.FixedAmount && discountValue < 0)
        {
            throw new DomainException("Fixed discount amounts cannot be negative.");
        }
    }

    public bool IsValidAt(DateTimeOffset atUtc) =>
        IsActive && atUtc >= StartsAtUtc && (EndsAtUtc is null || atUtc < EndsAtUtc);

    /// <summary>
    /// Calculates the discount for an eligible amount. Returns zero below the minimum order amount and
    /// never returns more than the eligible amount.
    /// </summary>
    public decimal CalculateDiscount(decimal eligibleAmount)
    {
        var amount = Guard.NotNegativeAmount(eligibleAmount, "Eligible amount");

        if (amount < MinimumOrderAmount)
        {
            return 0m;
        }

        var discount = DiscountType == DiscountType.Percentage
            ? Money.Round(amount * DiscountValue / 100m)
            : DiscountValue;

        return Math.Min(discount, amount);
    }

    public void UpdateDetails(string name, string? description, DateTimeOffset updatedAtUtc)
    {
        SetDetails(name, description);
        MarkUpdated(updatedAtUtc);
    }

    public void UpdateDiscount(DiscountType discountType, decimal discountValue, DateTimeOffset updatedAtUtc)
    {
        SetDiscount(discountType, discountValue);
        MarkUpdated(updatedAtUtc);
    }

    public void UpdateMinimumOrderAmount(decimal minimumOrderAmount, DateTimeOffset updatedAtUtc)
    {
        MinimumOrderAmount = Guard.NotNegativeAmount(minimumOrderAmount, "Minimum order amount");
        MarkUpdated(updatedAtUtc);
    }

    public void UpdateSchedule(DateTimeOffset startsAtUtc, DateTimeOffset? endsAtUtc, DateTimeOffset updatedAtUtc)
    {
        SetSchedule(startsAtUtc, endsAtUtc);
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

    private void SetDiscount(DiscountType discountType, decimal discountValue)
    {
        ValidateDiscount(discountType, discountValue);
        DiscountType = discountType;
        DiscountValue = discountType == DiscountType.FixedAmount ? Money.Round(discountValue) : discountValue;
    }

    private void SetSchedule(DateTimeOffset startsAtUtc, DateTimeOffset? endsAtUtc)
    {
        Guard.Utc(startsAtUtc, "Offer start");

        if (endsAtUtc is { } ends)
        {
            Guard.Utc(ends, "Offer end");

            if (ends < startsAtUtc)
            {
                throw new DomainException("Offer end date cannot precede its start date.");
            }
        }

        StartsAtUtc = startsAtUtc;
        EndsAtUtc = endsAtUtc;
    }

    [MemberNotNull(nameof(Name))]
    private void SetDetails(string name, string? description)
    {
        Name = Guard.Required(name, "Offer name");
        Description = Guard.Optional(description);
    }
}
