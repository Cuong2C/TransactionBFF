namespace PartnerIntegration.Models;

public sealed record PartnerVerificationResponse(
    string PartnerId,
    bool Verified);
