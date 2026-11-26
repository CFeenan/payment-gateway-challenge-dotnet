using PaymentGateway.Api.Domain;
using PaymentGateway.Api.Http.Bank;
using PaymentGateway.Api.Repositories;

namespace PaymentGateway.Api.Services;

public class PaymentService : IPaymentService
{
    private readonly IBankHttpService _bankHttpService;
    private readonly IPaymentsRepository _paymentsRepository;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(
        IBankHttpService bankHttpService,
        IPaymentsRepository paymentsRepository,
        ILogger<PaymentService> logger)
    {
        _bankHttpService = bankHttpService;
        _paymentsRepository = paymentsRepository;
        _logger = logger;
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
                _logger.LogInformation(
                    "Idempotency replay. IdempotencyKey={IdempotencyKey} PaymentId={PaymentId} Status={Status}",
                    idempotencyKey, completedPayment.Id, completedPayment.Status);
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

        _logger.LogInformation(
            "Payment processed. PaymentId={PaymentId} Status={Status}", payment.Id, payment.Status);

        return payment;
    }

    public Payment? GetPayment(Guid id)
    {
        return _paymentsRepository.GetPayment(id);
    }
}

