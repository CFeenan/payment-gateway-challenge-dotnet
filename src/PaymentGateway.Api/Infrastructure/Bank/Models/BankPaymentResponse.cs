namespace PaymentGateway.Api.Infrastructure.Bank.Models;

public sealed class BankPaymentResponse
{
    public required bool Authorized { get; init; }
}
