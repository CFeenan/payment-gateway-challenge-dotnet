using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using PaymentGateway.Api.Controllers;
using PaymentGateway.Api.Controllers.Models;
using PaymentGateway.Api.Http.Bank;
using PaymentGateway.Api.Repositories;
using PaymentGateway.Api.Tests.TestDoubles;

using Xunit;

namespace PaymentGateway.Api.Tests.Integration;

public class PaymentIdempotencyTests: IDisposable
{
    private readonly StubBankHandler _bankHandler;
    private readonly WebApplicationFactory<PaymentsController> _app;
    private readonly HttpClient _client;

    public PaymentIdempotencyTests()
    {
        var authorizedResponse = JsonSerializer.Serialize(new { authorized = true });
        
        _bankHandler = new StubBankHandler(HttpStatusCode.OK, authorizedResponse);
        _app = new WebApplicationFactory<PaymentsController>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.AddHttpClient<IBankHttpService, BankHttpService>()
                        .ConfigurePrimaryHttpMessageHandler(() => _bankHandler);
                });
            });
        _client = _app.CreateClient();
    }
    
    public void Dispose()
    {
        _client.Dispose();
        _app.Dispose();
    }
    
    [Fact]
    public async Task ProcessPaymentAsync_MultipleSameRequests_ReturnsSingleProcessed()
    {
        //Arrange
        _client.DefaultRequestHeaders.Add("Idempotency-Key", Guid.NewGuid().ToString());

        var paymentRequest = NewPaymentRequest();
        var content = new StringContent(paymentRequest, Encoding.UTF8, "application/json");

        //Act
        using var responseOne = await _client.PostAsync("/api/payments", content);
        using var responseTwo = await _client.PostAsync("/api/payments", content);

        var resultOne = await responseOne.Content.ReadFromJsonAsync<PaymentResponse>();
        var resultTwo = await responseTwo.Content.ReadFromJsonAsync<PaymentResponse>();
        
        //Assert
        Assert.Equal(1, _bankHandler.RequestCount);
        
        Assert.Equal(responseOne.StatusCode, responseTwo.StatusCode);
        Assert.Equal(resultOne.Id, resultTwo.Id);
        Assert.Equal(resultOne.Amount, resultTwo.Amount);
    }

    [Fact]
    public async Task ProcessPaymentAsync_SimultaneousRequests_OneReceivesConflict()
    {
        //Arrange
        var key = Guid.NewGuid().ToString();
        var paymentsRepository = _app.Services.GetRequiredService<IPaymentsRepository>();
        
        _client.DefaultRequestHeaders.Add("Idempotency-Key", key);

        paymentsRepository.TryReservePaymentRequest(key, Guid.NewGuid());
        
        var paymentRequest = NewPaymentRequest();
        var content = new StringContent(paymentRequest, Encoding.UTF8, "application/json");
        
        //Act
        using var response = await _client.PostAsync("/api/payments", content);
        
        //Assert
        Assert.Equal(0, _bankHandler.RequestCount);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

    }

    private static string NewPaymentRequest()
    {
        var payment =  new PostPaymentRequest
        {
            CardNumber = "2222405343240123",
            ExpiryMonth = 4,
            ExpiryYear = DateTimeOffset.UtcNow.Year + 1,
            Currency = "GBP",
            Amount = 100,
            Cvv = "012"
        };
        
        return JsonSerializer.Serialize(payment);
    }
}