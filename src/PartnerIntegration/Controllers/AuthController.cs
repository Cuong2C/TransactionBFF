namespace PartnerIntegration.Controllers;

[ApiController]
[AllowAnonymous]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IJwtTokenIssuer _jwtTokenIssuer;
    private readonly JwtOptions _jwtOptions;

    public AuthController(IJwtTokenIssuer jwtTokenIssuer, IOptions<JwtOptions> jwtOptions)
    {
        _jwtTokenIssuer = jwtTokenIssuer;
        _jwtOptions = jwtOptions.Value;
    }

    [HttpPost("token")]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult Token(TokenRequest request)
    {
        var accessToken = _jwtTokenIssuer.Issue(request.ClientId, request.ClientSecret, request.PartnerId);
        if (accessToken is null)
        {
            return Unauthorized();
        }

        return Ok(new TokenResponse(accessToken, _jwtOptions.ExpiryMinutes * 60));
    }
}
