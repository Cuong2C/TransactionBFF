using Microsoft.AspNetCore.Diagnostics;
using Polly.CircuitBreaker;
using Polly.Timeout;
using RabbitMQ.Client.Exceptions;

namespace PartnerIntegration.Middleware;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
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
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            return false;
        }

        var (statusCode, title) = Map(exception);
        httpContext.Response.StatusCode = statusCode;

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception");
        }
        else
        {
            _logger.LogWarning(exception, "Handled dependency exception");
        }

        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Status = statusCode,
                Title = title,
                Extensions = { ["traceId"] = httpContext.TraceIdentifier }
            }
        });
    }

    private static (int StatusCode, string Title) Map(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            switch (current)
            {
                case TimeoutRejectedException:
                    return (StatusCodes.Status503ServiceUnavailable, "Partner verification timed out");
                case BrokenCircuitException:
                    return (StatusCodes.Status503ServiceUnavailable, "Partner verification is temporarily unavailable");
                case BrokerUnreachableException:
                    return (StatusCodes.Status503ServiceUnavailable, "Message broker is unavailable");
                case RabbitMQClientException:
                    return (StatusCodes.Status503ServiceUnavailable, "Message broker is unavailable");
                case HttpRequestException:
                    return (StatusCodes.Status503ServiceUnavailable, "Partner verification is unavailable");
            }
        }

        return (StatusCodes.Status500InternalServerError, "An unexpected error occurred");
    }
}
