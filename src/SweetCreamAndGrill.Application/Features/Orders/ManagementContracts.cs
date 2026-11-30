using System.ComponentModel.DataAnnotations;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Application.Features.Payments;
using SweetCreamAndGrill.Domain.Enums;

namespace SweetCreamAndGrill.Application.Features.Orders;

public sealed record OrderFilter(string? Number=null,OrderStatus? Status=null,OrderType? Type=null,PaymentMethod? Method=null,PaymentStatus? Payment=null,DateTimeOffset? From=null,DateTimeOffset? To=null,DateTimeOffset? RequestedFrom=null,DateTimeOffset? RequestedTo=null,[MaxLength(120)]string? Customer=null,bool? Scheduled=null,string Sort="CreatedAtUtc",bool Descending=true,[Range(1,1000000)]int Page=1,[Range(1,100)]int PageSize=25);
public sealed record OperationalOrder(Guid Id,string? Number,OrderType Type,OrderStatus Status,PaymentMethod? Method,PaymentStatus? Payment,string Customer,int ItemCount,decimal Total,string Currency,DateTimeOffset Created,DateTimeOffset? Requested,DateTimeOffset? Estimated,string? Notes,string? Postcode);
public sealed record HistoryEntry(Guid Id,OrderStatus? Previous,OrderStatus Status,DateTimeOffset At,string? Operator,string? Notes);
public sealed record ManagedOrder(OrderDetails Order,string Email,string Phone,string? Notes,string? DeliveryInstructions,RefundView[] Refunds,string? FinancialIssue,HistoryEntry[] History,string[] AllowedActions,string Version);
public sealed record OrderActionInput([MaxLength(500)]string? Reason=null,[MaxLength(500)]string? Message=null,[Range(1,10080)]int? PreparationMinutes=null,DateTimeOffset? Estimate=null,bool CashReceived=false);
public sealed record SalesDay(DateTime Day,decimal Gross);
public sealed record DashboardSummary(int Submitted,int Pending,int Accepted,int Preparing,int ReadyForCollection,int OutForDelivery,int Completed,int Rejected,int Cancelled,int Collection,int Delivery,int Upcoming,decimal? Captured,decimal? Refunded,decimal? Net,string Currency)
{
    public DateOnly From { get; init; } public DateOnly Through { get; init; } public string Zone { get; init; } = "";
    public int AwaitingPayment { get; init; } public decimal? Gross { get; init; } public decimal? Average { get; init; }
    public decimal? Cash { get; init; } public decimal? Card { get; init; } public SalesDay[]? Days { get; init; }
}
public interface IOrderManagement
{
    Task<Page<OperationalOrder>> List(OrderFilter filter,bool live,CancellationToken ct);
    Task<ManagedOrder> Details(Guid id,CancellationToken ct);
    Task<HistoryEntry[]> History(Guid id,CancellationToken ct);
    Task Act(Guid id,string action,OrderActionInput input,string? version,CancellationToken ct);
    Task<DashboardSummary> Summary(bool financial,CancellationToken ct,string? period=null,DateOnly? from=null,DateOnly? through=null);
}