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

    public async Task<Payment> ProcessPaymentAsync(PaymentDetails details, CancellationToken cancellationToken)
    {
        var status = await _bankHttpService.AuthorizeAsync(details, cancellationToken);

        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            Status = status,
            CardNumberLastFour = details.CardNumber[^4..],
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
        return _paymentsRepository.Get(id);
    }
}
