using System.Globalization;

namespace PartnerIntegration.Application.Validators;

public sealed class PartnerTransactionRequestValidator : AbstractValidator<PartnerTransactionRequest>
{
    private static readonly HashSet<string> Iso4217Codes = CultureInfo
        .GetCultures(CultureTypes.SpecificCultures)
        .Select(culture =>
        {
            try
            {
                return new RegionInfo(culture.Name).ISOCurrencySymbol;
            }
            catch (ArgumentException)
            {
                return null;
            }
        })
        .Where(code => !string.IsNullOrEmpty(code))
        .ToHashSet(StringComparer.OrdinalIgnoreCase)!;

    public PartnerTransactionRequestValidator()
    {
        RuleFor(request => request.PartnerId)
            .NotEmpty();

        RuleFor(request => request.TransactionReference)
            .NotEmpty();

        RuleFor(request => request.Amount)
            .GreaterThan(0);

        RuleFor(request => request.Currency)
            .NotEmpty()
            .Must(BeIso4217Currency)
            .WithMessage("Currency must be a valid ISO 4217 code.");

        RuleFor(request => request.Timestamp)
            .Must(timestamp => timestamp != default)
            .WithMessage("Timestamp is required.");
    }

    private static bool BeIso4217Currency(string? currency) =>
        !string.IsNullOrWhiteSpace(currency) && Iso4217Codes.Contains(currency);
}
