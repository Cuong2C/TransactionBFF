using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using PartnerIntegration.Middleware;
using Polly.CircuitBreaker;
using Polly.Timeout;
using RabbitMQ.Client.Exceptions;

namespace PartnerIntegration.Tests.Middleware;

public sealed class GlobalExceptionHandlerTests
{
    [Fact]
    public async Task TryHandleAsync_WhenTimeout_Returns503()
    {
        var context = await HandleAsync(new TimeoutRejectedException());

        Assert.Equal(StatusCodes.Status503ServiceUnavailable, context.HttpContext.Response.StatusCode);
        Assert.Equal("Partner verification timed out", context.ProblemDetails.Title);
        Assert.True(context.ProblemDetails.Extensions.ContainsKey("traceId"));
    }

    [Fact]
    public async Task TryHandleAsync_WhenBrokenCircuit_Returns503()
    {
        var context = await HandleAsync(new BrokenCircuitException("circuit open"));

        Assert.Equal(StatusCodes.Status503ServiceUnavailable, context.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task TryHandleAsync_WhenBrokerUnreachable_Returns503()
    {
        var context = await HandleAsync(new BrokerUnreachableException(new Exception("down")));

        Assert.Equal(StatusCodes.Status503ServiceUnavailable, context.HttpContext.Response.StatusCode);
        Assert.Equal("Message broker is unavailable", context.ProblemDetails.Title);
    }

    [Fact]
    public async Task TryHandleAsync_WhenHttpRequestException_Returns503()
    {
        var context = await HandleAsync(new HttpRequestException("verify failed"));

        Assert.Equal(StatusCodes.Status503ServiceUnavailable, context.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task TryHandleAsync_WhenUnexpected_Returns500()
    {
        var context = await HandleAsync(new InvalidOperationException("boom"));

        Assert.Equal(StatusCodes.Status500InternalServerError, context.HttpContext.Response.StatusCode);
        Assert.Equal("An unexpected error occurred", context.ProblemDetails.Title);
    }

    [Fact]
    public async Task TryHandleAsync_WhenClientCanceled_DoesNotHandle()
    {
        var cts = new CancellationTokenSource();
        cts.Cancel();
        var httpContext = new DefaultHttpContext { RequestAborted = cts.Token };
        var problemDetails = new Mock<IProblemDetailsService>();
        var sut = new GlobalExceptionHandler(problemDetails.Object, NullLogger<GlobalExceptionHandler>.Instance);

        var handled = await sut.TryHandleAsync(httpContext, new OperationCanceledException(), CancellationToken.None);

        Assert.False(handled);
        problemDetails.Verify(p => p.TryWriteAsync(It.IsAny<ProblemDetailsContext>()), Times.Never);
    }

    private static async Task<ProblemDetailsContext> HandleAsync(Exception exception)
    {
        ProblemDetailsContext? captured = null;
        var problemDetails = new Mock<IProblemDetailsService>();
        problemDetails
            .Setup(p => p.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
            .Callback<ProblemDetailsContext>(ctx => captured = ctx)
            .Returns(new ValueTask<bool>(true));

        var httpContext = new DefaultHttpContext();
        var sut = new GlobalExceptionHandler(problemDetails.Object, NullLogger<GlobalExceptionHandler>.Instance);

        var handled = await sut.TryHandleAsync(httpContext, exception, CancellationToken.None);

        Assert.True(handled);
        Assert.NotNull(captured);
        return captured;
    }
}
