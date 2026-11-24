namespace PaymentGateway.Api.Application.Exceptions;

public sealed class BankUnavailableException : Exception
{
    public BankUnavailableException(Exception innerException)
        : base("The bank is unavailable.", innerException)
    {
    }
}
