namespace PartnerIntegration.Models;

public sealed record PartnerTransactionRequest(
    string PartnerId,
    string TransactionReference,
    decimal Amount,
    string Currency,
    DateTimeOffset Timestamp);
