using SweetCreamAndGrill.Domain.Common;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Domain.Exceptions;
using SweetCreamAndGrill.Domain.ValueObjects;

namespace SweetCreamAndGrill.Domain.Entities.Payments;

/// <summary>
/// Payment for an order (aggregate root for its refunds). Payment status is independent of the
/// order fulfilment status. Card numbers, CVV values and other sensitive credentials are never stored;
/// only provider references are kept.
/// </summary>
public sealed class Payment : AuditableEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private Payment()
    {
    }
#pragma warning restore CS8618

    private readonly List<Refund> _refunds = [];

    public Payment(
        Guid orderId,
        PaymentMethod paymentMethod,
        Money amount,
        DateTimeOffset createdAtUtc,
        string? provider = null)
        : base(createdAtUtc)
    {
        ArgumentNullException.ThrowIfNull(amount);

        if (amount.Amount < 0)
        {
            throw new DomainException("Payment amount cannot be negative.");
        }

        OrderId = Guard.NotEmpty(orderId, "Order");
        PaymentMethod = Guard.DefinedEnum(paymentMethod, "Payment method");
        Amount = amount.Amount;
        CurrencyCode = amount.CurrencyCode;
        Provider = Guard.Optional(provider);
        PaymentStatus = PaymentStatus.Pending;
    }

    public Guid OrderId { get; private set; }

    public PaymentMethod PaymentMethod { get; private set; }

    public PaymentStatus PaymentStatus { get; private set; }

    public decimal Amount { get; private set; }

    public string CurrencyCode { get; private set; }

    public string? Provider { get; private set; }

    public string? ProviderPaymentId { get; private set; }
    public DateTimeOffset? ExpiresAtUtc { get; private set; }
    public string? ReconciliationIssue { get; private set; }
    public Guid? CashConfirmedBy { get; private set; }
    public void ConfirmCash(Guid operatorId,DateTimeOffset now)
    {
        if(PaymentMethod!=PaymentMethod.Cash) throw new DomainException("Not a cash payment.");
        var actor=Guard.NotEmpty(operatorId,"Operator"); MarkPaid(now); CashConfirmedBy=actor;
    }
    public void OpenCardSession(DateTimeOffset expires) { if (PaymentMethod != PaymentMethod.Card || expires <= CreatedAtUtc) throw new DomainException("Invalid card session."); ExpiresAtUtc=Guard.Utc(expires,"Expiry"); }
    public void BindIntent(string id) { if (Provider != "Stripe" || ProviderPaymentId != null && ProviderPaymentId != id) throw new DomainException("Inconsistent payment identifier."); ProviderPaymentId=Guard.Required(id,"Intent"); }
    public void FlagIssue(string reason) => ReconciliationIssue=Guard.Required(reason,"Reconciliation issue");

    public string? FailureReason { get; private set; }

    public DateTimeOffset? PaidAtUtc { get; private set; }

    public IReadOnlyCollection<Refund> Refunds => _refunds.AsReadOnly();

    public bool IsCaptured => PaymentStatus is PaymentStatus.Paid or PaymentStatus.PartiallyRefunded or PaymentStatus.Refunded;

    public decimal RefundedAmount =>
        _refunds.Where(r => r.RefundStatus == RefundStatus.Succeeded).Sum(r => r.Amount);

    /// <summary>
    /// Captured amount not yet refunded or committed to an in-progress refund.
    /// </summary>
    public decimal RefundableAmount =>
        IsCaptured ? Amount - _refunds.Where(r => r.CountsTowardsRefundLimit).Sum(r => r.Amount) : 0m;

    public void MarkProcessing(string? providerPaymentId, DateTimeOffset updatedAtUtc)
    {
        EnsureStatus("processed", PaymentStatus.Pending);
        ProviderPaymentId = Guard.Optional(providerPaymentId) ?? ProviderPaymentId;
        PaymentStatus = PaymentStatus.Processing;
        MarkUpdated(updatedAtUtc);
    }

    public void MarkPaid(DateTimeOffset paidAtUtc, string? providerPaymentId = null)
    {
        EnsureStatus("marked as paid", PaymentStatus.Pending, PaymentStatus.Processing);
        ProviderPaymentId = Guard.Optional(providerPaymentId) ?? ProviderPaymentId;
        PaidAtUtc = Guard.Utc(paidAtUtc, "Paid timestamp");
        FailureReason = null;
        PaymentStatus = PaymentStatus.Paid;
        MarkUpdated(paidAtUtc);
    }

    public void MarkFailed(string failureReason, DateTimeOffset updatedAtUtc)
    {
        EnsureStatus("marked as failed", PaymentStatus.Pending, PaymentStatus.Processing);
        FailureReason = Guard.Required(failureReason, "Failure reason");
        PaymentStatus = PaymentStatus.Failed;
        MarkUpdated(updatedAtUtc);
    }

    public void Cancel(DateTimeOffset updatedAtUtc)
    {
        EnsureStatus("cancelled", PaymentStatus.Pending, PaymentStatus.Processing);
        PaymentStatus = PaymentStatus.Cancelled;
        MarkUpdated(updatedAtUtc);
    }

    /// <summary>
    /// Requests a refund against the captured amount. The aggregate refund limit is validated against
    /// the refunds known to this payment; concurrent refund requests must additionally be serialised
    /// transactionally by the Application and Infrastructure layers.
    /// </summary>
    public Refund RequestRefund(decimal amount, string? reason, DateTimeOffset requestedAtUtc)
    {
        if (!IsCaptured)
        {
            throw new DomainException("Only captured payments can be refunded.");
        }

        if (amount <= 0)
        {
            throw new DomainException("Refund amount must be greater than zero.");
        }

        var refundAmount = Money.Round(amount);

        if (refundAmount > RefundableAmount)
        {
            throw new DomainException("Refund amount exceeds the remaining refundable amount of the payment.");
        }

        var refund = new Refund(Id, refundAmount, reason, requestedAtUtc);
        _refunds.Add(refund);
        MarkUpdated(requestedAtUtc);
        return refund;
    }

    public void MarkRefundProcessing(Guid refundId, string? providerRefundId, DateTimeOffset updatedAtUtc)
    {
        GetRefund(refundId).MarkProcessing(providerRefundId);
        MarkUpdated(updatedAtUtc);
    }

    public void CompleteRefund(Guid refundId, string? providerRefundId, DateTimeOffset processedAtUtc)
    {
        GetRefund(refundId).MarkSucceeded(providerRefundId, processedAtUtc);
        PaymentStatus = RefundedAmount >= Amount ? PaymentStatus.Refunded : PaymentStatus.PartiallyRefunded;
        MarkUpdated(processedAtUtc);
    }

    public void FailRefund(Guid refundId, DateTimeOffset processedAtUtc)
    {
        GetRefund(refundId).MarkFailed(processedAtUtc);
        MarkUpdated(processedAtUtc);
    }

    public void CancelRefund(Guid refundId, DateTimeOffset processedAtUtc)
    {
        GetRefund(refundId).MarkCancelled(processedAtUtc);
        MarkUpdated(processedAtUtc);
    }

    private Refund GetRefund(Guid refundId) =>
        _refunds.SingleOrDefault(r => r.Id == refundId)
        ?? throw new DomainException("Refund was not found for this payment.");

    private void EnsureStatus(string action, params PaymentStatus[] allowedStatuses)
    {
        if (!allowedStatuses.Contains(PaymentStatus))
        {
            throw new DomainException($"A payment in status {PaymentStatus} cannot be {action}.");
        }
    }
}
