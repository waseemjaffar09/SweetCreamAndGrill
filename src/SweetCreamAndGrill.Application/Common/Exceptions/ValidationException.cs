namespace SweetCreamAndGrill.Application.Common.Exceptions;

public sealed class ValidationException(IDictionary<string, string[]> errors) : Exception("One or more fields are invalid.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors.ToDictionary(x => x.Key, x => x.Value.ToArray());
}