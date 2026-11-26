using PaymentGateway.Api.Domain;
using PaymentGateway.Api.Http.Bank;
using PaymentGateway.Api.Repositories;

namespace PaymentGateway.Api.Services;

public class PaymentService : IPaymentService
{
    private readonly IBankHttpService _bankHttpService;
    private readonly IPaymentsRepository _paymentsRepository;

    public PaymentService(IBankHttpService bankHttpService, IPaymentsRepository paymentsRepository)
    {
        _bankHttpService = bankHttpService;
        _paymentsRepository = paymentsRepository;
    }

    public async Task<Payment> ProcessPaymentAsync(
        PaymentDetails details, 
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var paymentId = Guid.NewGuid();
        
        var reserved = _paymentsRepository.TryReservePaymentRequest(idempotencyKey, paymentId);

        if (!reserved && idempotencyKey is not null)
        {
            var completedPayment = _paymentsRepository.FindPaymentByIdempotencyKey(idempotencyKey);

            if (completedPayment is not null)
            {
                return completedPayment;
            }

            throw new PaymentInProgressException();
        }

        var status = await _bankHttpService.AuthorizeAsync(details, cancellationToken);
        
        var payment = new Payment
        {
            Id = paymentId,
            IdempotencyKey = idempotencyKey,
            Status = status,
            FinalFourCardDigits = details.CardNumber[^4..],
            ExpiryMonth = details.ExpiryMonth,
            ExpiryYear = details.ExpiryYear,
            Currency = details.Currency,
            Amount = details.Amount
        };

        _paymentsRepository.Add(payment);
        return payment;
    }

    public Payment? GetPayment(Guid id)
    {
        return _paymentsRepository.GetPayment(id);
    }
}

