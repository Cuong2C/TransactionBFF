namespace PartnerIntegration.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/internal/partners")]
public sealed class PartnerVerificationController : ControllerBase
{
    private static readonly TimeSpan TimeoutSimulationDelay = TimeSpan.FromSeconds(15);

    [HttpGet("{partnerId}/verify")]
    public async Task<ActionResult<PartnerVerificationResponse>> Verify(
        string partnerId,
        CancellationToken cancellationToken)
    {
        if (Random.Shared.NextDouble() < 0.3)
        {
            await Task.Delay(TimeoutSimulationDelay, cancellationToken);
        }

        return Ok(new PartnerVerificationResponse(partnerId, Verified: true));
    }
}
