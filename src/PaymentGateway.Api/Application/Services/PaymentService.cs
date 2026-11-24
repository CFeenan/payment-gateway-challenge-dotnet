using PaymentGateway.Api.Application.Interfaces;
using PaymentGateway.Api.Application.Models;
using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Application.Services;

public class PaymentService
{
    private readonly IBankService _bankService;
    private readonly IPaymentsRepository _paymentsRepository;

    public PaymentService(IBankService bankService, IPaymentsRepository paymentsRepository)
    {
        _bankService = bankService;
        _paymentsRepository = paymentsRepository;
    }

    public async Task<Payment> ProcessPaymentAsync(PaymentDetails details, CancellationToken cancellationToken)
    {
        var status = await _bankService.AuthorizeAsync(details, cancellationToken);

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
