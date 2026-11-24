using System.Collections.Concurrent;

using PaymentGateway.Api.Application.Interfaces;
using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Infrastructure.Repositories;

public sealed class PaymentsRepository : IPaymentsRepository
{
    private readonly ConcurrentDictionary<Guid, Payment> _payments = new();

    public void Add(Payment payment)
    {
        _payments[payment.Id] = payment;
    }

    public Payment? Get(Guid id)
    {
        _payments.TryGetValue(id, out var payment);
        return payment;
    }
}
