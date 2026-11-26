using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Services;

public interface IPaymentService
{
    Task<Payment> ProcessPaymentAsync(PaymentDetails details, string? idempotencyKey, CancellationToken cancellationToken);

    Payment? GetPayment(Guid id);
}
