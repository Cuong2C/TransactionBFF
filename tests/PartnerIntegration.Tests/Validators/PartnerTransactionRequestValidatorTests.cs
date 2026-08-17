using FluentValidation.TestHelper;
using PartnerIntegration.Application.Validators;

namespace PartnerIntegration.Tests.Validators;

public sealed class PartnerTransactionRequestValidatorTests
{
    private readonly PartnerTransactionRequestValidator _validator = new();

    [Fact]
    public void ValidRequest_Passes()
    {
        var result = _validator.TestValidate(CreateRequest());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void AmountZero_Fails()
    {
        var result = _validator.TestValidate(CreateRequest() with { Amount = 0 });

        result.ShouldHaveValidationErrorFor(request => request.Amount);
    }

    [Fact]
    public void AmountNegative_Fails()
    {
        var result = _validator.TestValidate(CreateRequest() with { Amount = -1 });

        result.ShouldHaveValidationErrorFor(request => request.Amount);
    }

    [Fact]
    public void MissingPartnerId_Fails()
    {
        var result = _validator.TestValidate(CreateRequest() with { PartnerId = "" });

        result.ShouldHaveValidationErrorFor(request => request.PartnerId);
    }

    [Fact]
    public void MissingTransactionReference_Fails()
    {
        var result = _validator.TestValidate(CreateRequest() with { TransactionReference = "" });

        result.ShouldHaveValidationErrorFor(request => request.TransactionReference);
    }

    [Fact]
    public void MissingCurrency_Fails()
    {
        var result = _validator.TestValidate(CreateRequest() with { Currency = "" });

        result.ShouldHaveValidationErrorFor(request => request.Currency);
    }

    [Fact]
    public void InvalidCurrency_Fails()
    {
        var result = _validator.TestValidate(CreateRequest() with { Currency = "XXXZ" });

        result.ShouldHaveValidationErrorFor(request => request.Currency);
    }

    [Fact]
    public void MissingTimestamp_Fails()
    {
        var result = _validator.TestValidate(CreateRequest() with { Timestamp = default });

        result.ShouldHaveValidationErrorFor(request => request.Timestamp);
    }

    private static PartnerTransactionRequest CreateRequest() =>
        new("P-1001", "TXN-99823", 250.00m, "USD", DateTimeOffset.Parse("2024-05-10T14:30:00Z"));
}
