namespace PaymentGateway.Api.Http.Bank;

public sealed class InvalidBankResponseException : Exception
{
    public InvalidBankResponseException(Exception innerException)
        : base("The bank returned an unexpected response.", innerException)
    {
    }
}
