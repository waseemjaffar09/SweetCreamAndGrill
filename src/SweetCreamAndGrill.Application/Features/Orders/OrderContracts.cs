using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Domain.ValueObjects;

namespace SweetCreamAndGrill.Application.Features.Orders;

public sealed record Merchant(string Name,string? Phone,string? Email,Address? CollectionAddress);
public sealed record OrderExtra(Guid ModifierGroupId,Guid ModifierOptionId,string Group,string Option,decimal AdditionalPrice,int Quantity);
public sealed record OrderLine(Guid ProductId,Guid? ProductVariantId,string ProductName,string? VariantName,int Quantity,decimal UnitPrice,decimal ModifierTotal,decimal TotalPrice,string? SpecialInstructions,OrderExtra[] Modifiers);
public sealed record OrderSummary(Guid OrderId,string? OrderNumber,OrderStatus OrderStatus,OrderType OrderType,PaymentStatus? PaymentStatus,decimal TotalAmount,string CurrencyCode,DateTimeOffset CreatedAtUtc);
public sealed record OrderDetails(OrderSummary Summary,PaymentMethod? PaymentMethod,string CustomerName,Address? DeliveryAddress,Merchant? Restaurant,decimal Subtotal,decimal DiscountAmount,decimal DeliveryCharge,DateTimeOffset? RequestedFulfillmentAtUtc,DateTimeOffset? EstimatedFulfillmentAtUtc,DateTimeOffset UpdatedAtUtc,OrderLine[] Items,string? Promotion,string? Coupon,string? DeliveryZone);
public sealed record OrderState(Guid OrderId,string? OrderNumber,OrderStatus OrderStatus,PaymentStatus? PaymentStatus,DateTimeOffset? EstimatedFulfillmentAtUtc,DateTimeOffset? RequestedFulfillmentAtUtc,DateTimeOffset UpdatedAtUtc,string Message,OrderType OrderType,DateTimeOffset CreatedAtUtc,long OrderVersion);
public interface ICustomerOrders
{
    Task<OrderSummary[]> History(int page,int pageSize,OrderStatus? status,DateTimeOffset? from,DateTimeOffset? to,CancellationToken ct);
    Task<OrderDetails> Details(Guid id,string? guest,CancellationToken ct);
    Task<OrderState> Status(Guid id,string? guest,CancellationToken ct);
}