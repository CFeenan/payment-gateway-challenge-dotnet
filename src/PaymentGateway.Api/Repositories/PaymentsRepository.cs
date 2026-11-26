using System.Collections.Concurrent;

using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Repositories;

public sealed class PaymentsRepository : IPaymentsRepository
{
    private readonly ConcurrentDictionary<Guid, Payment> _payments = new();
    private readonly ConcurrentDictionary<string, (Guid, PaymentRequestProgress)> _trackedPaymentProgress = new();

    public void Add(Payment payment)
    {
        _payments[payment.Id] = payment;

        if (payment.IdempotencyKey is not null)
        {
            _trackedPaymentProgress[payment.IdempotencyKey] =
                (payment.Id, PaymentRequestProgress.Complete);
        }    }

    public Payment? GetPayment(Guid id)
    {
        _payments.TryGetValue(id, out var payment);
        return payment;
    }

    public bool TryReservePaymentRequest(string? idempotencyKey, Guid paymentId)
    {
        if (idempotencyKey == null)
        {
            return false;
        }
        
        return _trackedPaymentProgress.TryAdd(
            idempotencyKey,(paymentId, PaymentRequestProgress.InProgress));
    }

    public Payment? FindPaymentByIdempotencyKey(string idempotencyKey)
    {
        if (!_trackedPaymentProgress.TryGetValue(idempotencyKey, out (Guid, PaymentRequestProgress) storedPayment))
        {
            return null;
        }
        
        if (storedPayment.Item2 == PaymentRequestProgress.InProgress)
        {
            return null;
        }

        return GetPayment(storedPayment.Item1);
    }
}