using Microsoft.EntityFrameworkCore;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Application.Features.Promotions;
using SweetCreamAndGrill.Domain.Entities.Promotions;
using SweetCreamAndGrill.Domain.Enums;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Catalogue;

internal sealed partial class CatalogueService : IPromotionService
{
    private IQueryable<Offer> FilterOffers(Guid r,PromotionFilter f) => db.Offers.Where(o => o.RestaurantId == r && (f.OfferType == null || o.OfferType == f.OfferType) && (f.DiscountType == null || o.DiscountType == f.DiscountType) && (f.ValidAt == null || (o.StartsAtUtc <= f.ValidAt && (o.EndsAtUtc == null || o.EndsAtUtc > f.ValidAt))));
    public async Task<Page<AdminOffer>> Offers(Guid? id,PromotionFilter f,CancellationToken ct)
    {
        var q = FilterOffers(await Location(ct),f).AsNoTracking().Where(o => (id == null || o.Id == id) && (f.IsActive == null || o.IsActive == f.IsActive) && (f.Search == null || o.Name.Contains(f.Search)));
        var count = await q.CountAsync(ct);
        var items = await q.OrderBy(o => o.Name).ThenBy(o => o.Id).Skip((f.Page-1)*f.PageSize).Take(f.PageSize).Select(o => new AdminOffer(o.Id,new OfferInput(o.Name,o.Description,o.OfferType,o.DiscountType,o.DiscountValue,o.MinimumOrderAmount,o.StartsAtUtc,o.EndsAtUtc,o.IsAutomatic,o.IsPublic),o.IsActive,o.UpdatedAtUtc)).ToArrayAsync(ct);
        return new(items,f.Page,f.PageSize,count);
    }
    public async Task<Page<AdminCoupon>> Coupons(Guid? id,PromotionFilter f,CancellationToken ct)
    {
        var offers = FilterOffers(await Location(ct),f).Select(o => o.Id);
        var q = db.Coupons.AsNoTracking().Where(c => offers.Contains(c.OfferId) && (id == null || c.Id == id) && (f.IsActive == null || c.IsActive == f.IsActive) && (f.Search == null || c.Code.Contains(f.Search)));
        var count = await q.CountAsync(ct);
        return new(await q.OrderBy(c => c.Code).ThenBy(c => c.Id).Skip((f.Page-1)*f.PageSize).Take(f.PageSize).Select(c => new AdminCoupon(c.Id,c.OfferId,c.Code,c.MaximumUsageCount,c.UsageCount,c.IsActive,c.UpdatedAtUtc)).ToArrayAsync(ct),f.Page,f.PageSize,count);
    }
    public async Task<PublicOffer[]> Public(CancellationToken ct)
    {
        var r = await Location(ct); var now = clock.GetUtcNow();
        var q = FilterOffers(r,new(ValidAt:now)).Where(o => o.IsPublic && o.IsActive);
        return await q.OrderBy(o => o.Name).ThenBy(o => o.Id).Select(o => new PublicOffer(o.Id,o.Name,o.Description,o.OfferType,o.DiscountType,o.DiscountValue,o.MinimumOrderAmount,o.StartsAtUtc,o.EndsAtUtc,db.OfferProducts.Where(p => p.OfferId == o.Id).Select(p => p.ProductId).ToArray())).ToArrayAsync(ct);
    }
    private async Task<Offer> OwnOffer(Guid r,Guid id,CancellationToken ct) => await db.Offers.SingleOrDefaultAsync(o => o.RestaurantId == r && o.Id == id,ct) ?? throw new NotFoundException("Offer",id);
    public Task<Guid> Offer(Guid? id,OfferInput x,DateTimeOffset? revision,CancellationToken ct) => Write("OfferSaved",async r =>
    {
        var now = clock.GetUtcNow(); CatalogueRules.Price(x.MinimumOrderAmount);
        if (x.DiscountValue <= 0 || x.DiscountValue >= 100000000000000m || decimal.Round(x.DiscountValue,4) != x.DiscountValue || x.EndsAtUtc <= x.StartsAtUtc) throw CatalogueRules.Invalid("offer","Invalid discount or validity period.");
        if (x.DiscountType == DiscountType.FixedAmount) CatalogueRules.Price(x.DiscountValue);
        var start = x.StartsAtUtc.ToUniversalTime(); var end = x.EndsAtUtc?.ToUniversalTime();
        var o = id == null ? new Offer(r,x.Name,x.OfferType,x.DiscountType,x.DiscountValue,x.MinimumOrderAmount,start,end,now,x.Description) : await OwnOffer(r,id.Value,ct);
        if (id == null) db.Add(o); else { Revision(o.UpdatedAtUtc,revision); o.UpdateDetails(x.Name,x.Description,now); o.UpdateDiscount(x.DiscountType,x.DiscountValue,now); o.UpdateMinimumOrderAmount(x.MinimumOrderAmount,now); o.UpdateSchedule(start,end,now); }
        o.ConfigureActivation(x.OfferType,x.IsAutomatic,x.IsPublic,now); return o.Id;
    },ct);
    public Task<Guid> Coupon(Guid? id,CouponInput x,DateTimeOffset? revision,CancellationToken ct) => Write("CouponSaved",async r =>
    {
        await OwnOffer(r,x.OfferId,ct); var now = clock.GetUtcNow();
        var c = id == null ? new Coupon(x.OfferId,x.Code,now,x.MaximumUsageCount) : await db.Coupons.SingleOrDefaultAsync(c => c.Id == id && c.OfferId == x.OfferId,ct) ?? throw new NotFoundException("Coupon",id);
        if (id == null) db.Add(c); else { Revision(c.UpdatedAtUtc,revision); c.UpdateCode(x.Code,now); c.UpdateMaximumUsageCount(x.MaximumUsageCount,now); } return c.Id;
    },ct);
    public Task Status(Guid id,bool coupon,bool active,CancellationToken ct) => Write(coupon ? "CouponStatusChanged" : "OfferStatusChanged",async r =>
    {
        var now = clock.GetUtcNow();
        if (coupon) { var c = await db.Coupons.SingleOrDefaultAsync(c => c.Id == id && db.Offers.Any(o => o.Id == c.OfferId && o.RestaurantId == r),ct) ?? throw new NotFoundException("Coupon",id); if (active) c.Activate(now); else c.Deactivate(now); }
        else { var o = await OwnOffer(r,id,ct); if (active) o.Activate(now); else o.Deactivate(now); } return id;
    },ct);
    public async Task<Guid[]> Eligible(Guid id,CancellationToken ct) { await OwnOffer(await Location(ct),id,ct); return await db.OfferProducts.Where(p => p.OfferId == id).OrderBy(p => p.ProductId).Select(p => p.ProductId).ToArrayAsync(ct); }
    public Task ReplaceEligible(Guid id,Guid[] products,CancellationToken ct) => Write("OfferProductsChanged",async r =>
    {
        var o = await OwnOffer(r,id,ct);
        if ((o.OfferType != OfferType.ProductDiscount && products.Length != 0) || products.Distinct().Count() != products.Length || await P(r).CountAsync(p => products.Contains(p.Id) && !p.IsArchived,ct) != products.Length) throw CatalogueRules.Invalid("products","Invalid product assignments.");
        await db.OfferProducts.Where(p => p.OfferId == id).ExecuteDeleteAsync(ct); db.OfferProducts.AddRange(products.Select(p => new OfferProduct(id,p))); return id;
    },ct);
}