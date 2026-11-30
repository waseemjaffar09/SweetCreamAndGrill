using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Authentication;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Application.Features.Orders;
using SweetCreamAndGrill.Application.Features.Restaurant.Services;
using SweetCreamAndGrill.Domain.Entities.Orders;
using SweetCreamAndGrill.Domain.Enums;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Checkout;

internal sealed class CustomerOrders(ApplicationDbContext db,IRestaurantRepository restaurant,ICurrentUserService user,TimeProvider clock) : ICustomerOrders
{
    private IQueryable<Order> Owned(Guid restaurantId,string? guest)
    {
        var q = db.Orders.AsNoTracking().Where(o => o.RestaurantId == restaurantId);
        if (user.IsAuthenticated) { var identity = user.UserId; return q.Where(o => identity != null && db.Customers.Any(c => c.Id == o.CustomerId && c.IsActive && c.IdentityUserId == identity)); }
        var hash = BasketService.GuestHash(guest); var now = clock.GetUtcNow();
        return q.Where(o => hash != null && o.CustomerId == null && db.Set<CheckoutReceipt>().Any(r => r.OrderId == o.Id && r.GuestAccessHash == hash && r.GuestExpires > now));
    }
    private IQueryable<OrderSummary> Summaries(IQueryable<Order> q) => q.Select(o => new OrderSummary(o.Id,o.OrderNumber,o.OrderStatus,o.OrderType,db.Payments.Where(p => p.OrderId == o.Id).OrderByDescending(p => p.CreatedAtUtc).ThenByDescending(p => p.Id).Select(p => (PaymentStatus?)p.PaymentStatus).FirstOrDefault(),o.TotalAmount,o.CurrencyCode,o.CreatedAtUtc));
    public async Task<OrderSummary[]> History(int page,int pageSize,OrderStatus? status,DateTimeOffset? from,DateTimeOffset? to,CancellationToken ct)
    {
        if (!user.IsAuthenticated) throw new NotFoundException("Orders","current");
        if (page < 1 || pageSize is < 1 or > 100 || (long)(page-1)*pageSize > int.MaxValue || from > to || status.HasValue && !Enum.IsDefined(status.Value)) throw CatalogueRules.Invalid("filter","Invalid pagination, date range or status.");
        var q = Owned((await restaurant.LocationAsync(false,ct)).Id,null);
        if (status.HasValue) q=q.Where(o => o.OrderStatus == status); if (from.HasValue) q=q.Where(o => o.CreatedAtUtc >= from); if (to.HasValue) q=q.Where(o => o.CreatedAtUtc < to);
        return await Summaries(q.OrderByDescending(o => o.CreatedAtUtc).ThenByDescending(o => o.Id).Skip((page-1)*pageSize).Take(pageSize)).ToArrayAsync(ct);
    }
    public async Task<OrderDetails> Details(Guid id,string? guest,CancellationToken ct)
    {
        var q = Owned((await restaurant.LocationAsync(false,ct)).Id,guest);
        return await DetailsFrom(q,id,ct);
    }
    internal async Task<OrderDetails> DetailsFrom(IQueryable<Order> q,Guid id,CancellationToken ct)
    {
        var o = await q.Include(x => x.OrderItems).ThenInclude(i => i.OrderItemModifiers).AsSplitQuery().SingleOrDefaultAsync(x => x.Id == id,ct) ?? throw new NotFoundException("Order",id);
        var receipt = await db.Set<CheckoutReceipt>().AsNoTracking().SingleOrDefaultAsync(x => x.OrderId == id,ct);
        var payment = await db.Payments.AsNoTracking().Where(p => p.OrderId == id).OrderByDescending(p => p.CreatedAtUtc).ThenByDescending(p => p.Id).Select(p => new {p.PaymentStatus,p.PaymentMethod}).FirstOrDefaultAsync(ct);
        return new(new(id,o.OrderNumber,o.OrderStatus,o.OrderType,payment?.PaymentStatus,o.TotalAmount,o.CurrencyCode,o.CreatedAtUtc),payment?.PaymentMethod,o.CustomerFirstName+" "+o.CustomerLastName,o.DeliveryAddress,receipt == null ? null : JsonSerializer.Deserialize<Merchant>(receipt.MerchantJson),o.Subtotal,o.DiscountAmount,o.DeliveryCharge,o.RequestedFulfillmentAtUtc,o.EstimatedFulfillmentAtUtc,o.UpdatedAtUtc,
            o.OrderItems.OrderBy(i => i.Id).Select(i => new OrderLine(i.ProductId,i.ProductVariantId,i.ProductName,i.VariantName,i.Quantity,i.UnitPrice,i.ModifierTotal,i.TotalPrice,i.SpecialInstructions,i.OrderItemModifiers.OrderBy(m => m.Id).Select(m => new OrderExtra(m.ModifierGroupId,m.ModifierOptionId,m.ModifierGroupName,m.ModifierOptionName,m.AdditionalPrice,m.Quantity)).ToArray())).ToArray(),receipt?.OfferName,receipt?.CouponCode,receipt?.ZoneName);
    }
    public async Task<OrderState> Status(Guid id,string? guest,CancellationToken ct)
    {
        var q = Owned((await restaurant.LocationAsync(false,ct)).Id,guest);
        return await q.Where(o => o.Id == id).Select(o => new OrderState(o.Id,o.OrderNumber,o.OrderStatus,db.Payments.Where(p => p.OrderId == id).OrderByDescending(p => p.CreatedAtUtc).ThenByDescending(p => p.Id).Select(p => (PaymentStatus?)p.PaymentStatus).FirstOrDefault(),o.EstimatedFulfillmentAtUtc,o.RequestedFulfillmentAtUtc,o.UpdatedAtUtc,o.OrderStatus == OrderStatus.Pending ? "Awaiting restaurant acceptance." : o.OrderStatus.ToString(),o.OrderType,o.CreatedAtUtc,o.TrackingVersion)).SingleOrDefaultAsync(ct) ?? throw new NotFoundException("Order",id);
    }
}