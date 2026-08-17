namespace PartnerIntegration.Application.Services;

public class PartnerTransactionService : IPartnerTransactionService
{
    private readonly IPartnerVerifier _partnerVerifier;
    private readonly IMessagePublisher _messagePublisher;
    private readonly RabbitMqOptions _rabbitMqOptions;

    public PartnerTransactionService(
        IPartnerVerifier partnerVerifier,
        IMessagePublisher messagePublisher,
        IOptions<RabbitMqOptions> rabbitMqOptions)
    {
        _partnerVerifier = partnerVerifier;
        _messagePublisher = messagePublisher;
        _rabbitMqOptions = rabbitMqOptions.Value;
    }

    public async Task<AcceptTransactionStatus> AcceptAsync(
        PartnerTransactionRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var verification = await _partnerVerifier.VerifyAsync(request.PartnerId, cancellationToken);
        if (!verification.Verified)
        {
            return AcceptTransactionStatus.PartnerNotVerified;
        }

        var message = new PartnerTransactionMessage(
            request.PartnerId,
            request.TransactionReference,
            request.Amount,
            request.Currency,
            request.Timestamp);

        await _messagePublisher.PublishAsync(message, _rabbitMqOptions.QueueName, cancellationToken);

        return AcceptTransactionStatus.Accepted;
    }
}
