using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using QuickBite.Application.Common.Exceptions;
using QuickBite.Domain.Common;

namespace QuickBite.Api.Common;

/// <summary>
/// The only place exceptions become HTTP responses. Controllers never catch anything.
/// </summary>
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var problem = exception switch
        {
            ValidationException ex => ValidationProblem(ex.Errors
                .GroupBy(e => ToCamelCase(e.PropertyName))
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())),
            DomainValidationException ex => ValidationProblem(new Dictionary<string, string[]>
            {
                [ToCamelCase(ex.Field)] = [ex.Message],
            }),
            NotFoundException ex => Problem(StatusCodes.Status404NotFound, "The requested resource was not found.", ex.Message),
            ConflictException ex => Problem(StatusCodes.Status409Conflict, ex.Title, ex.Message, ex.Extensions),
            BusinessRuleViolationException ex => Problem(StatusCodes.Status422UnprocessableEntity, ex.Title, ex.Message, ex.Extensions),
            _ => null,
        };

        if (problem is null)
        {
            logger.UnexpectedError(exception, httpContext.Request.Method, httpContext.Request.Path);
            problem = Problem(StatusCodes.Status500InternalServerError, "An unexpected error occurred.");
        }

        httpContext.Response.StatusCode = problem.Status!.Value;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    private static ValidationProblemDetails ValidationProblem(Dictionary<string, string[]> errors) =>
        new(errors) { Status = StatusCodes.Status400BadRequest };

    private static ProblemDetails Problem(
        int status,
        string title,
        string? detail = null,
        IReadOnlyDictionary<string, object?>? extensions = null)
    {
        var problem = new ProblemDetails { Status = status, Title = title, Detail = detail };

        foreach (var (key, value) in extensions ?? new Dictionary<string, object?>())
        {
            problem.Extensions[key] = value;
        }

        return problem;
    }

    // FluentValidation reports C# property paths ("Items[0].Quantity"); clients send camelCase JSON.
    private static string ToCamelCase(string propertyPath) =>
        string.Join('.', propertyPath.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}
