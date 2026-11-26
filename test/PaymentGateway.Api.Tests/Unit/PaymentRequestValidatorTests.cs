using PaymentGateway.Api.Controllers.Models;
using PaymentGateway.Api.Validators;
using Xunit;

namespace PaymentGateway.Api.Tests.Unit;

public class PaymentRequestValidatorTests
{
    [Theory]
    [InlineData(11, 2026)]
    [InlineData(12, 2026)]
    public void RejectsExpiryInTheCurrentMonthOrEarlier(int expiryMonth, int expiryYear)
    {
        // Arrange
        var today = new DateOnly(2026, 12, 1);
        var request = CreateValidRequest();
        request.ExpiryMonth = expiryMonth;
        request.ExpiryYear = expiryYear;

        // Act
        var errors = PaymentRequestValidator.Validate(request, today);

        // Assert
        Assert.Contains("expiryYear", errors.Keys);
    }

    [Fact]
    public void AcceptsExpiryInTheNextMonthAcrossAChangeOfYear()
    {
        // Arrange
        var today = new DateOnly(2026, 12, 1);
        var request = CreateValidRequest();
        request.ExpiryMonth = 1;
        request.ExpiryYear = 2027;

        // Act
        var errors = PaymentRequestValidator.Validate(request, today);

        // Assert
        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("12345678901234", "012")]
    [InlineData("1234567890123456789", "0123")]
    public void AcceptsTheShortestAndLongestCardNumbersAndCvvs(string cardNumber, string cvv)
    {
        // Arrange
        var today = new DateOnly(2026, 12, 1);
        var request = CreateValidRequest();
        request.CardNumber = cardNumber;
        request.Cvv = cvv;

        // Act
        var errors = PaymentRequestValidator.Validate(request, today);

        // Assert
        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("1234567890123")]
    [InlineData("12345678901234567890")]
    [InlineData("1234567890123A")]
    public void RejectsCardNumbersWithTheWrongLengthOrNonDigits(string cardNumber)
    {
        // Arrange
        var today = new DateOnly(2026, 12, 1);
        var request = CreateValidRequest();
        request.CardNumber = cardNumber;

        // Act
        var errors = PaymentRequestValidator.Validate(request, today);

        // Assert
        Assert.Contains("cardNumber", errors.Keys);
    }

    [Theory]
    [InlineData("12")]
    [InlineData("12345")]
    [InlineData("12A")]
    public void RejectsCvvsWithTheWrongLengthOrNonDigits(string cvv)
    {
        // Arrange
        var today = new DateOnly(2026, 12, 1);
        var request = CreateValidRequest();
        request.Cvv = cvv;

        // Act
        var errors = PaymentRequestValidator.Validate(request, today);

        // Assert
        Assert.Contains("cvv", errors.Keys);
    }

    [Fact]
    public void ReportsEachInvalidFieldInTheSameRequest()
    {
        // Arrange
        var today = new DateOnly(2026, 12, 1);
        var request = CreateValidRequest();
        request.ExpiryMonth = 13;
        request.Currency = "JPY";
        request.Amount = null;

        // Act
        var errors = PaymentRequestValidator.Validate(request, today);

        // Assert
        Assert.Contains("expiryMonth", errors.Keys);
        Assert.Contains("currency", errors.Keys);
        Assert.Contains("amount", errors.Keys);
    }

    private static PostPaymentRequest CreateValidRequest()
    {
        return new PostPaymentRequest
        {
            CardNumber = "2222405343240123",
            ExpiryMonth = 4,
            ExpiryYear = 2027,
            Currency = "GBP",
            Amount = 100,
            Cvv = "012"
        };
    }
}
