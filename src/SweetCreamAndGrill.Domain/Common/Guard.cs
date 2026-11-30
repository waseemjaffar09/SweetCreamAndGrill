using System.Text.RegularExpressions;
using SweetCreamAndGrill.Domain.Exceptions;
using SweetCreamAndGrill.Domain.ValueObjects;

namespace SweetCreamAndGrill.Domain.Common;

/// <summary>
/// Shared invariant checks used by domain entities and value objects.
/// </summary>
internal static partial class Guard
{
    public static string Required(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException($"{fieldName} is required.");
        }

        return value.Trim();
    }

    public static string? Optional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static Guid NotEmpty(Guid value, string fieldName)
    {
        if (value == Guid.Empty)
        {
            throw new DomainException($"{fieldName} identifier is required.");
        }

        return value;
    }

    public static decimal NotNegativeAmount(decimal value, string fieldName)
    {
        if (value < 0)
        {
            throw new DomainException($"{fieldName} cannot be negative.");
        }

        return Money.Round(value);
    }

    public static int NotNegative(int value, string fieldName)
    {
        if (value < 0)
        {
            throw new DomainException($"{fieldName} cannot be negative.");
        }

        return value;
    }

    public static DateTimeOffset Utc(DateTimeOffset value, string fieldName)
    {
        if (value.Offset != TimeSpan.Zero)
        {
            throw new DomainException($"{fieldName} must be a UTC timestamp.");
        }

        return value;
    }

    public static T DefinedEnum<T>(T value, string fieldName)
        where T : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new DomainException($"{fieldName} is invalid.");
        }

        return value;
    }

    public static string Slug(string? value)
    {
        var slug = Required(value, "Slug").ToLowerInvariant();

        if (!SlugRegex().IsMatch(slug))
        {
            throw new DomainException("Slug may only contain lowercase letters, digits and single hyphens.");
        }

        return slug;
    }

    public static string Email(string? value, string fieldName)
    {
        var email = Required(value, fieldName);

        if (!EmailRegex().IsMatch(email))
        {
            throw new DomainException($"{fieldName} is not a valid email address.");
        }

        return email;
    }

    public static string? OptionalEmail(string? value, string fieldName) =>
        Optional(value) is null ? null : Email(value, fieldName);

    public static string CurrencyCode(string? value)
    {
        var code = Required(value, "Currency code").ToUpperInvariant();

        if (!CurrencyCodeRegex().IsMatch(code))
        {
            throw new DomainException("Currency code must be a three-letter ISO 4217 code.");
        }

        return code;
    }

    public static string CountryCode(string? value)
    {
        var code = Required(value, "Country code").ToUpperInvariant();

        if (!CountryCodeRegex().IsMatch(code))
        {
            throw new DomainException("Country code must be a two-letter ISO 3166-1 code.");
        }

        return code;
    }

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    private static partial Regex SlugRegex();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRegex();

    [GeneratedRegex("^[A-Z]{3}$")]
    private static partial Regex CurrencyCodeRegex();

    [GeneratedRegex("^[A-Z]{2}$")]
    private static partial Regex CountryCodeRegex();
}
