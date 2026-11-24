using System.Net;
using System.Text.Json;

using PaymentGateway.Api.Application.Exceptions;
using PaymentGateway.Api.Application.Interfaces;
using PaymentGateway.Api.Application.Models;
using PaymentGateway.Api.Domain;
using PaymentGateway.Api.Infrastructure.Bank.Models;

namespace PaymentGateway.Api.Infrastructure.Bank;

public sealed class BankHttpService : IBankService
{
    private readonly HttpClient _httpClient;

    public BankHttpService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<PaymentStatus> AuthorizeAsync(PaymentDetails details, CancellationToken cancellationToken)
    {
        var bankRequest = new BankPaymentRequest
        {
            CardNumber = details.CardNumber,
            ExpiryDate = FormattableString.Invariant($"{details.ExpiryMonth:00}/{details.ExpiryYear:0000}"),
            Currency = details.Currency,
            Amount = details.Amount,
            Cvv = details.Cvv
        };

        try
        {
            using var response = await _httpClient.PostAsJsonAsync("payments", bankRequest, cancellationToken);
            response.EnsureSuccessStatusCode();

            var bankPayment = await response.Content.ReadFromJsonAsync<BankPaymentResponse>(cancellationToken);
            if (bankPayment is null)
            {
                throw new JsonException("The bank returned an empty payment response.");
            }

            if (bankPayment.Authorized)
            {
                return PaymentStatus.Authorized;
            }

            return PaymentStatus.Declined;
        }
        catch (HttpRequestException exception)
        {
            if (exception.StatusCode is null || exception.StatusCode == HttpStatusCode.ServiceUnavailable)
            {
                throw new BankUnavailableException(exception);
            }

            throw new InvalidBankResponseException(exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new BankUnavailableException(exception);
        }
        catch (JsonException exception)
        {
            throw new InvalidBankResponseException(exception);
        }
    }
}
