namespace PaymentGateway.Api.Http.Bank.Models;

public sealed class BankPaymentResponse
{
    public required bool Authorized { get; init; }
}
