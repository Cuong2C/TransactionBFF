namespace PartnerIntegration.Controllers;

[ApiController]
[Authorize]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/partner/transactions")]
public sealed class PartnerTransactionController : ControllerBase
{
    private readonly IPartnerTransactionService _partnerTransactionService;

    public PartnerTransactionController(IPartnerTransactionService partnerTransactionService)
    {
        _partnerTransactionService = partnerTransactionService;
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        PartnerTransactionRequest request,
        CancellationToken cancellationToken)
    {
        var tokenPartnerId = User.FindFirstValue("partnerId");
        if (!string.Equals(tokenPartnerId, request.PartnerId, StringComparison.Ordinal))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var status = await _partnerTransactionService.AcceptAsync(request, cancellationToken);

        return status switch
        {
            AcceptTransactionStatus.Accepted => Accepted(),
            AcceptTransactionStatus.PartnerNotVerified => StatusCode(StatusCodes.Status403Forbidden),
            _ => throw new InvalidOperationException($"Unhandled status '{status}'.")
        };
    }
}
