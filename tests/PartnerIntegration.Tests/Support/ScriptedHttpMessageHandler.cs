using System.Text;

namespace PartnerIntegration.Tests.Support;

internal sealed class ScriptedHttpMessageHandler : HttpMessageHandler
{
    private readonly Queue<Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>> _steps = new();

    public int CallCount { get; private set; }

    public void Enqueue(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> step)
    {
        _steps.Enqueue(step);
    }

    public void EnqueueJson(HttpStatusCode statusCode, string json)
    {
        Enqueue((_, _) =>
        {
            var response = new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
            return Task.FromResult(response);
        });
    }

    public void EnqueueStatus(HttpStatusCode statusCode)
    {
        Enqueue((_, _) => Task.FromResult(new HttpResponseMessage(statusCode)));
    }

    public void EnqueueDelay(TimeSpan delay)
    {
        Enqueue(async (_, cancellationToken) =>
        {
            await Task.Delay(delay, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        CallCount++;
        return _steps.Dequeue()(request, cancellationToken);
    }
}
