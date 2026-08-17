namespace PartnerIntegration.Infrastructure.PartnerVerification;

public class PartnerVerificationClient : IPartnerVerifier
{
    private readonly HttpClient _httpClient;

    public PartnerVerificationClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<PartnerVerificationResponse> VerifyAsync(
        string partnerId,
        CancellationToken cancellationToken)
    {
        var path = $"api/internal/partners/{Uri.EscapeDataString(partnerId)}/verify";
        var result = await _httpClient.GetFromJsonAsync<PartnerVerificationResponse>(path, cancellationToken);
        if (result is null)
        {
            throw new InvalidOperationException("Partner verification returned an empty response.");
        }

        return result;
    }
}
