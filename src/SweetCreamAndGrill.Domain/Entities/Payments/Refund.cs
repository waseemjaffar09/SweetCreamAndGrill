using SweetCreamAndGrill.Domain.Common;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Domain.Exceptions;

namespace SweetCreamAndGrill.Domain.Entities.Payments;

/// <summary>
/// Refund against a <see cref="Payment"/>. Created and changed only through the payment aggregate.
/// </summary>
public sealed class Refund : BaseEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private Refund()
    {
    }
#pragma warning restore CS8618

    internal Refund(Guid paymentId, decimal amount, string? reason, DateTimeOffset createdAtUtc)
    {
        if (amount <= 0)
        {
            throw new DomainException("Refund amount must be greater than zero.");
        }

        PaymentId = paymentId;
        Amount = amount;
        Reason = Guard.Optional(reason);
        CreatedAtUtc = Guard.Utc(createdAtUtc, "Refund timestamp");
        RefundStatus = RefundStatus.Pending;
    }

    public Guid PaymentId { get; private set; }

    public decimal Amount { get; private set; }

    public RefundStatus RefundStatus { get; private set; }

    public string? ProviderRefundId { get; private set; }

    public string? Reason { get; private set; }
    public Guid? RequestedBy { get; private set; }
    public string? KeyHash { get; private set; }
    public void AuditRequest(Guid administrator,string hash) { if (RequestedBy.HasValue) throw new DomainException("Refund already requested."); RequestedBy=Guard.NotEmpty(administrator,"Administrator"); KeyHash=hash; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset? ProcessedAtUtc { get; private set; }

    /// <summary>
    /// Pending, processing and succeeded refunds reserve part of the captured amount.
    /// </summary>
    internal bool CountsTowardsRefundLimit =>
        RefundStatus is RefundStatus.Pending or RefundStatus.Processing or RefundStatus.Succeeded;

    internal void MarkProcessing(string? providerRefundId)
    {
        EnsureStatus(RefundStatus.Pending);
        ProviderRefundId = Guard.Optional(providerRefundId) ?? ProviderRefundId;
        RefundStatus = RefundStatus.Processing;
    }

    internal void MarkSucceeded(string? providerRefundId, DateTimeOffset processedAtUtc)
    {
        EnsureStatus(RefundStatus.Pending, RefundStatus.Processing);
        ProviderRefundId = Guard.Optional(providerRefundId) ?? ProviderRefundId;
        Complete(RefundStatus.Succeeded, processedAtUtc);
    }

    internal void MarkFailed(DateTimeOffset processedAtUtc)
    {
        EnsureStatus(RefundStatus.Pending, RefundStatus.Processing);
        Complete(RefundStatus.Failed, processedAtUtc);
    }

    internal void MarkCancelled(DateTimeOffset processedAtUtc)
    {
        EnsureStatus(RefundStatus.Pending);
        Complete(RefundStatus.Cancelled, processedAtUtc);
    }

    private void Complete(RefundStatus status, DateTimeOffset processedAtUtc)
    {
        Guard.Utc(processedAtUtc, "Refund processed timestamp");

        if (processedAtUtc < CreatedAtUtc)
        {
            throw new DomainException("Refund processed timestamp cannot precede its creation.");
        }

        RefundStatus = status;
        ProcessedAtUtc = processedAtUtc;
    }

    private void EnsureStatus(params RefundStatus[] allowedStatuses)
    {
        if (!allowedStatuses.Contains(RefundStatus))
        {
            throw new DomainException($"A refund in status {RefundStatus} cannot be changed this way.");
        }
    }
}
