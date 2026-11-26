using PaymentGateway.Api.Controllers.Models;

namespace PaymentGateway.Api.Validators;

public static class PaymentRequestValidator
{
    private static readonly string[] SupportedCurrencies = ["GBP", "EUR", "USD"];

    public static Dictionary<string, string[]> Validate(PaymentRequest request, DateOnly today)
    {
        var errors = new Dictionary<string, string[]>();

        if (!HasValidDigits(request.CardNumber, 14, 19))
        {
            errors["cardNumber"] = ["Card number must contain 14 to 19 digits."];
        }

        if (request.ExpiryMonth is < 1 or > 12)
        {
            errors["expiryMonth"] = ["Expiry month must be between 1 and 12."];
        }

        if (request.ExpiryYear > 9999 || HasExpired(request.ExpiryMonth, request.ExpiryYear, today))
        {
            errors["expiryYear"] = ["Expiry month and year must be in the future."];
        }

        if (!SupportedCurrencies.Contains(request.Currency))
        {
            errors["currency"] = [$"Currency must be one of {string.Join(", ", SupportedCurrencies)}."];
        }

        if (request.Amount is null)
        {
            errors["amount"] = ["Amount is required in minor currency units."];
        }

        if (request.Amount <= 0)
        {
            errors["amount"] = ["Amount cannot be negative"];
        }

        if (!HasValidDigits(request.Cvv, 3, 4))
        {
            errors["cvv"] = ["CVV must contain 3 or 4 digits."];
        }

        return errors;
    }

    private static bool HasExpired(int month, int year, DateOnly today)
    {
        if (year == today.Year)
        {
            return month <= today.Month;
        }

        return year < today.Year;
    }

    private static bool HasValidDigits(string value, int minimumLength, int maximumLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length < minimumLength || value.Length > maximumLength)
        {
            return false;
        }

        return value.All(char.IsAsciiDigit);
    }
}
