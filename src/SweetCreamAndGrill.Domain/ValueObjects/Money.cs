using SweetCreamAndGrill.Domain.Common;
using SweetCreamAndGrill.Domain.Exceptions;

namespace SweetCreamAndGrill.Domain.ValueObjects;

/// <summary>
/// Immutable monetary amount in a single currency.
/// Amounts are rounded to two decimal places using <see cref="MidpointRounding.AwayFromZero"/>.
/// </summary>
public sealed record Money
{
    public const int DecimalPlaces = 2;

    public Money(decimal amount, string currencyCode)
    {
        CurrencyCode = Guard.CurrencyCode(currencyCode);
        Amount = Round(amount);
    }

    public decimal Amount { get; }

    public string CurrencyCode { get; }

    public static Money Zero(string currencyCode) => new(0m, currencyCode);

    public static decimal Round(decimal amount) =>
        decimal.Round(amount, DecimalPlaces, MidpointRounding.AwayFromZero);

    public Money Add(Money other)
    {
        EnsureSameCurrency(other);
        return new Money(Amount + other.Amount, CurrencyCode);
    }

    public Money Subtract(Money other)
    {
        EnsureSameCurrency(other);
        return new Money(Amount - other.Amount, CurrencyCode);
    }

    public Money Multiply(decimal factor) => new(Amount * factor, CurrencyCode);

    public static Money operator +(Money left, Money right) => left.Add(right);

    public static Money operator -(Money left, Money right) => left.Subtract(right);

    public static Money operator *(Money money, decimal factor) => money.Multiply(factor);

    public override string ToString() => $"{Amount:0.00} {CurrencyCode}";

    private void EnsureSameCurrency(Money other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (other.CurrencyCode != CurrencyCode)
        {
            throw new DomainException(
                $"Cannot combine amounts in different currencies ({CurrencyCode} and {other.CurrencyCode}).");
        }
    }
}
