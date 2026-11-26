using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Services;

public interface IPaymentService
{
    Task<Payment> ProcessPaymentAsync(PaymentDetails details, CancellationToken cancellationToken);

    Payment? GetPayment(Guid id);
}
