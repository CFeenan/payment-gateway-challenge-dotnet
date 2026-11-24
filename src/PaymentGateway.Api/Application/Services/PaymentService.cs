using PaymentGateway.Api.Application.Interfaces;
using PaymentGateway.Api.Application.Models;
using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Application.Services;

public class PaymentService
{
    private readonly IBankService _bankService;

    public PaymentService(IBankService bankService)
    {
        _bankService = bankService;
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

        return payment;
    }
}
