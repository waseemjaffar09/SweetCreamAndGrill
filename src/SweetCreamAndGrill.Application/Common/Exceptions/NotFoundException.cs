namespace SweetCreamAndGrill.Application.Common.Exceptions;

public sealed class NotFoundException(string resource, object identifier)
    : Exception($"{resource} '{identifier}' was not found.");