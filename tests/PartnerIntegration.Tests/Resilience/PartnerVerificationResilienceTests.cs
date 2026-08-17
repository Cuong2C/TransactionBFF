using Microsoft.Extensions.DependencyInjection;
using PartnerIntegration.Infrastructure.PartnerVerification;
using PartnerIntegration.Tests.Support;
using Polly;

namespace PartnerIntegration.Tests.Resilience;

public sealed class PartnerVerificationResilienceTests
{
    private const string VerifiedJson = """{"partnerId":"P-1001","verified":true}""";

    [Fact]
    public async Task VerifyAsync_WhenImmediateSuccess_CallsOnce()
    {
        var handler = new ScriptedHttpMessageHandler();
        handler.EnqueueJson(HttpStatusCode.OK, VerifiedJson);
        var verifier = CreateVerifier(handler);

        var result = await verifier.VerifyAsync("P-1001", CancellationToken.None);

        Assert.True(result.Verified);
        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public async Task VerifyAsync_WhenTimeoutThenTimeoutThenSuccess_CallsThreeTimes()
    {
        var handler = new ScriptedHttpMessageHandler();
        handler.EnqueueDelay(TimeSpan.FromSeconds(2));
        handler.EnqueueDelay(TimeSpan.FromSeconds(2));
        handler.EnqueueJson(HttpStatusCode.OK, VerifiedJson);
        var verifier = CreateVerifier(handler, attemptTimeout: TimeSpan.FromMilliseconds(50));

        var result = await verifier.VerifyAsync("P-1001", CancellationToken.None);

        Assert.True(result.Verified);
        Assert.Equal(3, handler.CallCount);
    }

    [Fact]
    public async Task VerifyAsync_WhenEveryAttemptTimesOut_FailsAfterMaxRetries()
    {
        var handler = new ScriptedHttpMessageHandler();
        handler.EnqueueDelay(TimeSpan.FromSeconds(2));
        handler.EnqueueDelay(TimeSpan.FromSeconds(2));
        handler.EnqueueDelay(TimeSpan.FromSeconds(2));
        handler.EnqueueDelay(TimeSpan.FromSeconds(2));
        var verifier = CreateVerifier(handler, attemptTimeout: TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<Exception>(() => verifier.VerifyAsync("P-1001", CancellationToken.None));
        Assert.Equal(4, handler.CallCount);
    }

    [Fact]
    public async Task VerifyAsync_WhenTransientHttpError_RetriesUntilSuccess()
    {
        var handler = new ScriptedHttpMessageHandler();
        handler.EnqueueStatus(HttpStatusCode.ServiceUnavailable);
        handler.EnqueueJson(HttpStatusCode.OK, VerifiedJson);
        var verifier = CreateVerifier(handler);

        var result = await verifier.VerifyAsync("P-1001", CancellationToken.None);

        Assert.True(result.Verified);
        Assert.Equal(2, handler.CallCount);
    }

    [Fact]
    public async Task VerifyAsync_WhenClientError_DoesNotRetry()
    {
        var handler = new ScriptedHttpMessageHandler();
        handler.EnqueueStatus(HttpStatusCode.NotFound);
        var verifier = CreateVerifier(handler);

        await Assert.ThrowsAsync<HttpRequestException>(
            () => verifier.VerifyAsync("P-1001", CancellationToken.None));
        Assert.Equal(1, handler.CallCount);
    }

    private static IPartnerVerifier CreateVerifier(
        ScriptedHttpMessageHandler handler,
        TimeSpan? attemptTimeout = null)
    {
        var services = new ServiceCollection();
        services.AddHttpClient<IPartnerVerifier, PartnerVerificationClient>(client =>
        {
            client.BaseAddress = new Uri("http://verification.test/");
            client.Timeout = Timeout.InfiniteTimeSpan;
        })
        .ConfigurePrimaryHttpMessageHandler(() => handler)
        .AddStandardResilienceHandler(options =>
        {
            options.AttemptTimeout.Timeout = attemptTimeout ?? TimeSpan.FromSeconds(3);
            options.Retry.MaxRetryAttempts = 3;
            options.Retry.Delay = TimeSpan.FromMilliseconds(1);
            options.Retry.BackoffType = DelayBackoffType.Constant;
            options.Retry.UseJitter = false;
        });

        return services.BuildServiceProvider().GetRequiredService<IPartnerVerifier>();
    }
}
