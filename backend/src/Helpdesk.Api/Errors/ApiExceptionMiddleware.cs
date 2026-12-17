using System.Text.Json;
using Helpdesk.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace Helpdesk.Api.Errors;

public sealed class ApiExceptionMiddleware(RequestDelegate next, ILogger<ApiExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (RequestValidationException exception)
        {
            var problem = new ValidationProblemDetails(exception.Errors.ToDictionary(pair => pair.Key, pair => pair.Value))
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "La solicitud contiene datos inválidos.",
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                Extensions = { ["traceId"] = context.TraceIdentifier }
            };
            await WriteAsync(context, problem);
        }
        catch (ResourceNotFoundException exception)
        {
            await WriteAsync(context, new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = exception.Message,
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.5",
                Extensions = { ["traceId"] = context.TraceIdentifier }
            });
        }
        catch (RequestConflictException exception)
        {
            await WriteAsync(context, new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = exception.Message,
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.10",
                Extensions = { ["traceId"] = context.TraceIdentifier }
            });
        }
        catch (UnauthorizedAccessException)
        {
            await WriteAsync(context, new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Se requiere una identidad autenticada válida.",
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.2",
                Extensions = { ["traceId"] = context.TraceIdentifier }
            });
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Error inesperado. TraceId: {TraceId}", context.TraceIdentifier);
            await WriteAsync(context, new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Ocurrió un error inesperado.",
                Type = "https://tools.ietf.org/html/rfc9110#section-15.6.1",
                Extensions = { ["traceId"] = context.TraceIdentifier }
            });
        }
    }

    private static async Task WriteAsync(HttpContext context, ProblemDetails problem)
    {
        if (context.Response.HasStarted)
            return;
        context.Response.Clear();
        context.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/problem+json";
        await JsonSerializer.SerializeAsync(context.Response.Body, problem, new JsonSerializerOptions(JsonSerializerDefaults.Web), context.RequestAborted);
    }
}
