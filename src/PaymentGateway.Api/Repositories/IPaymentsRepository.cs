using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Repositories;

public interface IPaymentsRepository
{
    void Add(Payment payment);
    Payment? GetPayment(Guid id);
    bool TryReservePaymentRequest(string? idempotencyKey, Guid paymentId);
    Payment? FindPaymentByIdempotencyKey(string idempotencyKey);
}
