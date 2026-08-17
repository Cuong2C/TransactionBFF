namespace PartnerIntegration.Application.Interfaces;

public interface IJwtTokenIssuer
{
    string? Issue(string clientId, string clientSecret, string partnerId);
}
