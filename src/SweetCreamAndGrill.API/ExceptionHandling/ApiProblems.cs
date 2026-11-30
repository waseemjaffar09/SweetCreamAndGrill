using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using SweetCreamAndGrill.API.Middleware;

namespace SweetCreamAndGrill.API.ExceptionHandling;

internal static class ApiProblems
{
    public static void Enrich(HttpContext context, ProblemDetails problem)
    {
        problem.Status ??= context.Response.StatusCode;
        problem.Type ??= "about:blank";
        problem.Title ??= ReasonPhrases.GetReasonPhrase(problem.Status.Value);
        problem.Detail ??= problem.Title;
        problem.Instance ??= context.Request.Path.Value;
        problem.Extensions["traceId"] = context.TraceIdentifier;
        problem.Extensions["correlationId"] = context.Items[CorrelationIdMiddleware.Header];
    }

    public static IActionResult InvalidModel(ActionContext action)
    {
        var errors = action.ModelState.Where(x => x.Value?.Errors.Count > 0)
            .ToDictionary(x => x.Key, _ => new[] { "Supply a valid value for this field." });
        var problem = new ValidationProblemDetails(errors) { Status = 400, Title = "Request validation failed", Detail = "Check the indicated fields." };
        Enrich(action.HttpContext, problem);
        return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
    }
}