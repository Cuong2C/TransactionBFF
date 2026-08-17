namespace PartnerIntegration.Application.Validators;

public sealed class TokenRequestValidator : AbstractValidator<TokenRequest>
{
    public TokenRequestValidator()
    {
        RuleFor(request => request.ClientId).NotEmpty();
        RuleFor(request => request.ClientSecret).NotEmpty();
        RuleFor(request => request.PartnerId).NotEmpty();
    }
}
