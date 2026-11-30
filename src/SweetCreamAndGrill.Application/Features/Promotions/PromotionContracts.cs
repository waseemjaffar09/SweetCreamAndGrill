using System.ComponentModel.DataAnnotations;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Domain.Enums;

namespace SweetCreamAndGrill.Application.Features.Promotions;

public sealed record OfferInput([Required,MaxLength(200)] string Name,[MaxLength(4000)] string? Description,OfferType OfferType,DiscountType DiscountType,decimal DiscountValue,decimal MinimumOrderAmount,DateTimeOffset StartsAtUtc,DateTimeOffset? EndsAtUtc,bool IsAutomatic,bool IsPublic);
public sealed record AdminOffer(Guid Id,OfferInput Settings,bool IsActive,DateTimeOffset UpdatedAtUtc);
public sealed record PublicOffer(Guid OfferId,string Name,string? Description,OfferType OfferType,DiscountType DiscountType,decimal DiscountValue,decimal MinimumOrderAmount,DateTimeOffset StartsAtUtc,DateTimeOffset? EndsAtUtc,Guid[] EligibleProductIds);
public sealed record CouponInput(Guid OfferId,[Required,MaxLength(50)] string Code,int? MaximumUsageCount);
public sealed record AdminCoupon(Guid Id,Guid OfferId,string Code,int? MaximumUsageCount,int UsageCount,bool IsActive,DateTimeOffset UpdatedAtUtc);
public sealed record PromotionFilter([MaxLength(120)] string? Search = null,bool? IsActive = null,OfferType? OfferType = null,DiscountType? DiscountType = null,DateTimeOffset? ValidAt = null,[Range(1,1000000)] int Page = 1,[Range(1,100)] int PageSize = 25);
public interface IPromotionService
{
    Task<Page<AdminOffer>> Offers(Guid? id,PromotionFilter filter,CancellationToken ct);
    Task<Page<AdminCoupon>> Coupons(Guid? id,PromotionFilter filter,CancellationToken ct);
    Task<PublicOffer[]> Public(CancellationToken ct);
    Task<Guid> Offer(Guid? id,OfferInput x,DateTimeOffset? revision,CancellationToken ct);
    Task<Guid> Coupon(Guid? id,CouponInput x,DateTimeOffset? revision,CancellationToken ct);
    Task Status(Guid id,bool coupon,bool active,CancellationToken ct);
    Task<Guid[]> Eligible(Guid id,CancellationToken ct);
    Task ReplaceEligible(Guid id,Guid[] products,CancellationToken ct);
}