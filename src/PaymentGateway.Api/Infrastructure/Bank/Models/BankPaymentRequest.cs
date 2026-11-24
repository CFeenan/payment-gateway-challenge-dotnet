using System.Text.Json.Serialization;

namespace PaymentGateway.Api.Infrastructure.Bank.Models;

public sealed class BankPaymentRequest
{
    [JsonPropertyName("card_number")]
    public required string CardNumber { get; init; }

    [JsonPropertyName("expiry_date")]
    public required string ExpiryDate { get; init; }

    public required string Currency { get; init; }
    public int Amount { get; init; }
    public required string Cvv { get; init; }
}
