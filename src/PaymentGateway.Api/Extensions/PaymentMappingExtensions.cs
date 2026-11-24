using PaymentGateway.Api.Application.Models;
using PaymentGateway.Api.Domain;
using PaymentGateway.Api.Models.Requests;
using PaymentGateway.Api.Models.Responses;

namespace PaymentGateway.Api.Extensions;

public static class PaymentMappingExtensions
{
    public static PaymentDetails ToPaymentDetails(this PostPaymentRequest request)
    {
        return new PaymentDetails
        {
            CardNumber = request.CardNumber,
            ExpiryMonth = request.ExpiryMonth,
            ExpiryYear = request.ExpiryYear,
            Currency = request.Currency,
            Amount = request.Amount ?? throw new ArgumentException("Payment amount is required.", nameof(request)),
            Cvv = request.Cvv
        };
    }

    public static PaymentResponse ToPaymentResponse(this Payment payment)
    {
        return new PaymentResponse
        {
            Id = payment.Id,
            Status = payment.Status,
            CardNumberLastFour = payment.CardNumberLastFour,
            ExpiryMonth = payment.ExpiryMonth,
            ExpiryYear = payment.ExpiryYear,
            Currency = payment.Currency,
            Amount = payment.Amount
        };
    }
}
