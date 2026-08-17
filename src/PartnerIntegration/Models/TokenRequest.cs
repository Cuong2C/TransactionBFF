namespace PartnerIntegration.Models;


public sealed record TokenRequest(string ClientId, string ClientSecret, string PartnerId);

public sealed record TokenResponse(string AccessToken, int ExpiresIn);