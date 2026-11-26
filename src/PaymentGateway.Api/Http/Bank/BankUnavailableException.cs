namespace PaymentGateway.Api.Http.Bank;

public sealed class BankUnavailableException : Exception
{
    public BankUnavailableException(Exception innerException)
        : base("The bank is unavailable.", innerException)
    {
    }
}
