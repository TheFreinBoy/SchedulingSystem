using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SchedulingSystem.Domain.Exceptions;

namespace SchedulingSystem.Api.Middleware;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            NotFoundException ex => (StatusCodes.Status404NotFound, "Ресурс не знайдено", ex.Message),
            DomainValidationException ex => (StatusCodes.Status400BadRequest, "Помилка валідації", ex.Message),
            ConflictException ex => (StatusCodes.Status409Conflict, "Конфлікт даних", ex.Message),
            AuthenticationFailedException ex => (StatusCodes.Status401Unauthorized, "Помилка входу", ex.Message),
            ForbiddenAccessException ex => (StatusCodes.Status403Forbidden, "Доступ заборонено", ex.Message),
            _ => (StatusCodes.Status500InternalServerError, "Внутрішня помилка сервера", "Сталася непередбачена помилка на сервері.")
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception occurred: {Message}", exception.Message);
        }

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }
}
