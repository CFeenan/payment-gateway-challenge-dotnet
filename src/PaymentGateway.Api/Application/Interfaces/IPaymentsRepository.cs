using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Application.Interfaces;

public interface IPaymentsRepository
{
    void Add(Payment payment);
    Payment? Get(Guid id);
}
