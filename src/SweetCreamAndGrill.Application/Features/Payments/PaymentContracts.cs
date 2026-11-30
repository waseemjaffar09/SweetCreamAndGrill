using System.ComponentModel.DataAnnotations;
using SweetCreamAndGrill.Domain.Enums;

namespace SweetCreamAndGrill.Application.Features.Payments;

public sealed record IntentCommand(Guid Restaurant,Guid Order,Guid Payment,long Amount);
public sealed record IntentEvidence(string Id,string Status,long Amount,long Received,string Currency,bool Live,Dictionary<string,string> Metadata,string? ClientSecret);
public sealed record RefundEvidence(string Id,string Intent,string Status,long Amount,string Currency,Dictionary<string,string> Metadata);
public sealed record GatewayEvent(string Id,string Type,string Resource,string? Parent,Guid? Operation);
public interface IPaymentGateway
{
    Task<IntentEvidence> CreatePaymentIntentAsync(IntentCommand command,CancellationToken ct);
    Task<IntentEvidence> RetrievePaymentIntentAsync(string id,CancellationToken ct);
    Task<IntentEvidence> CancelPaymentIntentAsync(string id,Guid payment,CancellationToken ct);
    Task<RefundEvidence> CreateRefundAsync(string intent,Guid refund,long amount,CancellationToken ct);
    Task<RefundEvidence> RetrieveRefundAsync(string id,CancellationToken ct);
    GatewayEvent Verify(string body,string signature);
}
public sealed record PaymentView(Guid PaymentId,Guid OrderId,string? OrderNumber,PaymentMethod Method,PaymentStatus Status,decimal Amount,string CurrencyCode,DateTimeOffset? ExpiresAtUtc,string? Resolution,DateTimeOffset CreatedAtUtc);
public sealed record PaymentSession(PaymentView Payment,string? PaymentIntentClientSecret,string? PublishableKey,string? Action);
public sealed record RefundInput(decimal Amount,[Required,MaxLength(500)] string Reason);
public sealed record PaymentBalance(decimal Captured, decimal Refunded, decimal Reserved, decimal Remaining, bool CanRefund);
public sealed record RefundView(Guid Id,Guid PaymentId,decimal Amount,RefundStatus Status,string? Reason,DateTimeOffset CreatedAtUtc,DateTimeOffset? ProcessedAtUtc);
public interface IPaymentOperations
{
    Task<PaymentMethod[]> Methods(CancellationToken ct);
    Task<PaymentSession> Customer(Guid order,string? guest,string action,CancellationToken ct);
    Task Webhook(string body,string signature,CancellationToken ct);
    Task<PaymentView[]> List(string? number,PaymentMethod? method,PaymentStatus? status,RefundStatus? refund,DateTimeOffset? from,DateTimeOffset? to,int page,int size,CancellationToken ct);
    Task<PaymentView> Detail(Guid payment,bool reconcile,CancellationToken ct);
    Task<PaymentBalance> Balance(Guid payment,CancellationToken ct);
    Task CancelUnpaid(Guid payment,CancellationToken ct);
    Task<RefundView[]> Refunds(Guid payment,CancellationToken ct);
    Task<RefundView> Refund(Guid id,bool reconcile,CancellationToken ct);
    Task<RefundView> CreateRefund(Guid payment,RefundInput input,string key,CancellationToken ct);
}