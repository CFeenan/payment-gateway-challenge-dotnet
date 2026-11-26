using System.Diagnostics;
using System.Net;
using System.Text.Json;

using PaymentGateway.Api.Domain;
using PaymentGateway.Api.Http.Bank.Models;
using PaymentGateway.Api.Services;

namespace PaymentGateway.Api.Http.Bank;

public sealed class BankHttpService : IBankHttpService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<BankHttpService> _logger;

    public BankHttpService(HttpClient httpClient, ILogger<BankHttpService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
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

        var stopwatch = Stopwatch.StartNew();

        try
        {
            using var response = await _httpClient.PostAsJsonAsync("payments", bankRequest, cancellationToken);
            response.EnsureSuccessStatusCode();

            var bankPayment = await response.Content.ReadFromJsonAsync<BankPaymentResponse>(cancellationToken);
            if (bankPayment is null)
            {
                throw new JsonException("The bank returned an empty payment response.");
            }

            var status = bankPayment.Authorized ? PaymentStatus.Authorized : PaymentStatus.Declined;
            _logger.LogInformation(
                "Bank call completed. Status={Status} LatencyMs={LatencyMs}",
                status, stopwatch.ElapsedMilliseconds);

            return status;
        }
        catch (HttpRequestException exception)
        {
            if (exception.StatusCode is null or HttpStatusCode.ServiceUnavailable)
            {
                _logger.LogWarning(
                    "Bank call failed: unavailable. LatencyMs={LatencyMs}", stopwatch.ElapsedMilliseconds);
                throw new BankUnavailableException(exception);
            }

            _logger.LogWarning(
                "Bank call failed: bad response. LatencyMs={LatencyMs}", stopwatch.ElapsedMilliseconds);
            throw new InvalidBankResponseException(exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(
                "Bank call failed: timeout. LatencyMs={LatencyMs}", stopwatch.ElapsedMilliseconds);
            throw new BankUnavailableException(exception);
        }
        catch (JsonException exception)
        {
            _logger.LogWarning(
                "Bank call failed: bad response. LatencyMs={LatencyMs}", stopwatch.ElapsedMilliseconds);
            throw new InvalidBankResponseException(exception);
        }
    }
}
