namespace PartnerIntegration.Application.Interfaces;

public interface IPartnerVerifier
{
    Task<PartnerVerificationResponse> VerifyAsync(string partnerId, CancellationToken cancellationToken);
}
