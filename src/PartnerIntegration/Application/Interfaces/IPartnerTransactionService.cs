namespace PartnerIntegration.Application.Interfaces;

public interface IPartnerTransactionService
{
    Task<AcceptTransactionStatus> AcceptAsync(
        PartnerTransactionRequest request,
        CancellationToken cancellationToken);
}
