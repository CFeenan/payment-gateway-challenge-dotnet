namespace PaymentGateway.Api.Domain;

public sealed class Payment
{
    public Guid Id { get; init; }
    public string? IdempotencyKey { get; init; }
    public PaymentStatus Status { get; init; }
    public required string FinalFourCardDigits { get; init; }
    public int ExpiryMonth { get; init; }
    public int ExpiryYear { get; init; }
    public required string Currency { get; init; }
    public int Amount { get; init; }
}
