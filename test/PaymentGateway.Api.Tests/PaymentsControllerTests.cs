using System.Net;
using System.Net.Http.Json;
using System.Text;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using PaymentGateway.Api.Application.Interfaces;
using PaymentGateway.Api.Controllers;
using PaymentGateway.Api.Domain;
using PaymentGateway.Api.Infrastructure.Bank;
using PaymentGateway.Api.Models.Requests;
using PaymentGateway.Api.Models.Responses;
using PaymentGateway.Api.Tests.TestDoubles;
using Xunit;

namespace PaymentGateway.Api.Tests;

public class PaymentsControllerTests
{
    [Fact]
    public async Task RetrievesAnExistingPayment()
    {
        // Arrange
        using var application = new WebApplicationFactory<PaymentsController>();
        using var client = application.CreateClient();
        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            Status = PaymentStatus.Authorized,
            CardNumberLastFour = "0123",
            ExpiryMonth = 4,
            ExpiryYear = 2031,
            Currency = "GBP",
            Amount = 100
        };

        var repository = application.Services.GetRequiredService<IPaymentsRepository>();
        repository.Add(payment);

        // Act
        using var response = await client.GetAsync($"/api/payments/{payment.Id}");
        var body = await response.Content.ReadFromJsonAsync<PaymentResponse>();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var actual = Assert.IsType<PaymentResponse>(body);
        Assert.Equal(payment.Id, actual.Id);
        Assert.Equal(payment.Status, actual.Status);
        Assert.Equal(payment.CardNumberLastFour, actual.CardNumberLastFour);
        Assert.Equal(payment.ExpiryMonth, actual.ExpiryMonth);
        Assert.Equal(payment.ExpiryYear, actual.ExpiryYear);
        Assert.Equal(payment.Currency, actual.Currency);
        Assert.Equal(payment.Amount, actual.Amount);
    }

    [Fact]
    public async Task ReturnsNotFoundForAnUnknownPayment()
    {
        // Arrange
        using var application = new WebApplicationFactory<PaymentsController>();
        using var client = application.CreateClient();
        var unknownId = Guid.NewGuid();

        // Act
        using var response = await client.GetAsync($"/api/payments/{unknownId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task RejectsInvalidPaymentsBeforeCallingTheBank()
    {
        // Arrange
        using var bank = new StubBankHandler(HttpStatusCode.ServiceUnavailable);
        using var webApplicationFactory = CreateApplicationWithBank(bank);
        using var client = webApplicationFactory.CreateClient();
        var request = CreateValidRequest();
        request.CardNumber = "123";

        // Act
        using var response = await client.PostAsJsonAsync("/api/payments", request);
        var body = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = Assert.IsType<ValidationProblemDetails>(body);
        Assert.Contains("cardNumber", problem.Errors.Keys);
        Assert.Equal(0, bank.RequestCount);
    }

    [Theory]
    [InlineData("""{"amount":100.5}""")]
    [InlineData("""{"amount":"100"}""")]
    public async Task RejectsAmountsThatAreNotJsonIntegers(string json)
    {
        // Arrange
        using var webApplicationFactory = new WebApplicationFactory<PaymentsController>();
        using var client = webApplicationFactory.CreateClient();
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        using var response = await client.PostAsync("/api/payments", content);
        var body = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = Assert.IsType<ValidationProblemDetails>(body);
        Assert.Contains("$.amount", problem.Errors.Keys);
    }

    [Fact]
    public async Task CallsTheBankOnceWhenItReturnsServiceUnavailable()
    {
        // Arrange
        using var bank = new StubBankHandler(HttpStatusCode.ServiceUnavailable);
        using var webApplicationFactory = CreateApplicationWithBank(bank);
        using var client = webApplicationFactory.CreateClient();
        var request = CreateValidRequest();

        // Act
        using var response = await client.PostAsJsonAsync("/api/payments", request);

        // Assert
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(1, bank.RequestCount);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "{}")]
    [InlineData(HttpStatusCode.OK, "invalid json")]
    [InlineData(HttpStatusCode.BadRequest, "")]
    public async Task ReturnsBadGatewayForAnUnexpectedBankResponse(HttpStatusCode bankStatus, string bankBody)
    {
        // Arrange
        using var bank = new StubBankHandler(bankStatus, bankBody);
        using var application = CreateApplicationWithBank(bank);
        using var client = application.CreateClient();
        var request = CreateValidRequest();

        // Act
        using var response = await client.PostAsJsonAsync("/api/payments", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal(1, bank.RequestCount);
    }

    private static WebApplicationFactory<PaymentsController> CreateApplicationWithBank(HttpMessageHandler bank)
    {
        return new WebApplicationFactory<PaymentsController>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.AddHttpClient<IBankService, BankHttpService>()
                        .ConfigurePrimaryHttpMessageHandler(() => bank);
                });
            });
    }

    private static PostPaymentRequest CreateValidRequest()
    {
        return new PostPaymentRequest
        {
            CardNumber = "2222405343240123",
            ExpiryMonth = 4,
            ExpiryYear = DateTimeOffset.UtcNow.Year + 1,
            Currency = "GBP",
            Amount = 100,
            Cvv = "012"
        };
    }
}
