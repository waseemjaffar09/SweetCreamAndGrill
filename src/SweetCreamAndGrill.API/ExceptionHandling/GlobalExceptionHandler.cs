using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Domain.Exceptions;

namespace SweetCreamAndGrill.API.ExceptionHandling;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (context.RequestAborted.IsCancellationRequested) return true;

        ProblemDetails problem = exception switch
        {
            ValidationException validation => new ValidationProblemDetails(new Dictionary<string, string[]>(validation.Errors))
                { Status = 400, Title = "Validation failed", Detail = validation.Message },
            DomainException => new() { Status = 400, Detail = "The request violates a business rule." },
            NotFoundException => new() { Status = 404, Detail = "The requested resource was not found." },
            ConflictException => new() { Status = 409, Detail = "The request conflicts with the current resource state." },
            _ => new() { Status = 500, Detail = "An unexpected error occurred." }
        };
        if (problem.Status == 500) logger.LogError(exception, "Unhandled API exception");
        context.Response.StatusCode = problem.Status!.Value;
        ApiProblems.Enrich(context, problem);
        await context.Response.WriteAsJsonAsync(problem, problem.GetType(), options: null, contentType: "application/problem+json", cancellationToken: cancellationToken);
        return true;
    }
}