using SweetCreamAndGrill.Domain.Exceptions;

namespace SweetCreamAndGrill.Domain.Common;

public abstract class AuditableEntity : BaseEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
    protected AuditableEntity()
    {
    }

    protected AuditableEntity(DateTimeOffset createdAtUtc)
    {
        Guard.Utc(createdAtUtc, "Created timestamp");
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset UpdatedAtUtc { get; private set; }

    protected void MarkUpdated(DateTimeOffset updatedAtUtc)
    {
        Guard.Utc(updatedAtUtc, "Updated timestamp");

        if (updatedAtUtc < CreatedAtUtc)
        {
            throw new DomainException("Updated timestamp cannot precede the creation timestamp.");
        }

        UpdatedAtUtc = updatedAtUtc;
    }
}
