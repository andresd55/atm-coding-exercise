using ATM.Application.Exceptions;
using ATM.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ATM.Api.ExceptionHandling;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private const int ClientClosedRequest = 499;

    private readonly IProblemDetailsService _problemDetailsService;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        IProblemDetailsService problemDetailsService,
        ILogger<GlobalExceptionHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException &&
            httpContext.RequestAborted.IsCancellationRequested)
        {
            _logger.LogDebug("The client cancelled the request.");
            httpContext.Response.StatusCode = ClientClosedRequest;

            return true;
        }

        var (statusCode, title) = exception switch
        {
            AccountNotFoundException =>
                (StatusCodes.Status404NotFound, "Account not found"),

            ConcurrencyConflictException =>
                (StatusCodes.Status409Conflict, "Concurrency conflict"),

            DomainException =>
                (StatusCodes.Status400BadRequest, "Invalid operation"),

            // Client errors raised by the server itself, such as an oversized body.
            BadHttpRequestException badRequest =>
                (badRequest.StatusCode, "Invalid request"),

            _ =>
                (StatusCodes.Status500InternalServerError, "An unexpected error occurred")
        };

        var isUnexpected = statusCode == StatusCodes.Status500InternalServerError;

        if (isUnexpected)
        {
            _logger.LogError(
                exception,
                "An unexpected error occurred while processing the request.");
        }
        else
        {
            _logger.LogWarning(
                "Request failed with status code {StatusCode}: {ErrorMessage}",
                statusCode,
                exception.Message);
        }

        httpContext.Response.StatusCode = statusCode;

        // Internal exception details are never exposed to clients.
        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = isUnexpected
                ? "An unexpected error occurred."
                : exception.Message,
            Instance = httpContext.Request.Path
        };

        problemDetails.Extensions["traceId"] = httpContext.TraceIdentifier;

        return await _problemDetailsService.TryWriteAsync(
            new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = problemDetails
            });
    }
}
