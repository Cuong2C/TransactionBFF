using System.IdentityModel.Tokens.Jwt;

namespace PartnerIntegration.Infrastructure.Auth;

public sealed class JwtTokenIssuer : IJwtTokenIssuer
{
    private readonly JwtOptions _options;

    public JwtTokenIssuer(IOptions<JwtOptions> options)
    {
        _options = options.Value;
    }

    public string? Issue(string clientId, string clientSecret, string partnerId)
    {
        var client = _options.Clients.FirstOrDefault(candidate =>
            candidate.ClientId == clientId && candidate.ClientSecret == clientSecret);

        if (client is null)
        {
            return null;
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims:
            [
                new Claim("partnerId", partnerId),
                new Claim(JwtRegisteredClaimNames.Sub, partnerId)
            ],
            expires: DateTime.UtcNow.AddMinutes(_options.ExpiryMinutes),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
