namespace SweetCreamAndGrill.Domain.Exceptions;

/// <summary>
/// Raised when a domain business rule or invariant is violated.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message)
        : base(message)
    {
    }
}
