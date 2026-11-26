using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using PaymentGateway.Api.Controllers.Models;
using PaymentGateway.Api.Controllers;
using PaymentGateway.Api.Domain;
using PaymentGateway.Api.Http.Bank;
using PaymentGateway.Api.Tests.Stubs;
using Xunit;

namespace PaymentGateway.Api.Tests.Integration;

public class PaymentsControllerTests : IDisposable
{
    private readonly StubBankHandler _bank = new(HttpStatusCode.OK, """{"authorized":true}""");
    private readonly WebApplicationFactory<PaymentsController> _app;
    private readonly HttpClient _client;

    public PaymentsControllerTests()
    {
        _app = CreateApplicationWithBank(_bank);
        _client = _app.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _app.Dispose();
    }

    [Fact]
    public async Task GetPayment_ProcessedPayment_ReturnsPaymentDetails()
    {
        // Arrange
        var request = CreateValidRequest();
        using var postResponse = await _client.PostAsJsonAsync("/api/payments", request);
        Assert.Equal(HttpStatusCode.OK, postResponse.StatusCode);
        var created = await ReadMaskedPayment(postResponse);
        Assert.NotEqual(Guid.Empty, created.Id);

        // Act
        using var response = await _client.GetAsync($"/api/payments/{created.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payment = await ReadMaskedPayment(response);
        Assert.Equal(created.Id, payment.Id);
        Assert.Equal(PaymentStatus.Authorized, payment.Status);
        Assert.Equal("0123", payment.CardNumberLastFour);
        Assert.Equal(request.ExpiryMonth, payment.ExpiryMonth);
        Assert.Equal(request.ExpiryYear, payment.ExpiryYear);
        Assert.Equal(request.Currency, payment.Currency);
        Assert.Equal(request.Amount, payment.Amount);
    }

    [Fact]
    public async Task GetPayment_UnknownId_ReturnsNotFound()
    {
        // Arrange
        var unknownId = Guid.NewGuid();

        // Act
        using var response = await _client.GetAsync($"/api/payments/{unknownId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ProcessPayment_InvalidCard_ReturnsBadRequest()
    {
        // Arrange
        var request = CreateValidRequest();
        request.CardNumber = "123";

        // Act
        using var response = await _client.PostAsJsonAsync("/api/payments", request);
        var body = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = Assert.IsType<ValidationProblemDetails>(body);
        Assert.Contains("cardNumber", problem.Errors.Keys);
        Assert.Equal(0, _bank.RequestCount);
    }

    [Theory]
    [InlineData("""{"amount":100.5}""")]
    [InlineData("""{"amount":"100"}""")]
    public async Task ProcessPayment_InvalidAmountFormat_ReturnsBadRequest(string json)
    {
        // Arrange
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        using var response = await _client.PostAsync("/api/payments", content);
        var body = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = Assert.IsType<ValidationProblemDetails>(body);
        Assert.Contains("$.amount", problem.Errors.Keys);
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, "", HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.OK, "{}", HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.OK, "invalid json", HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.BadRequest, "", HttpStatusCode.BadGateway)]
    public async Task ProcessPayment_BankError_ReturnsExpectedStatus(
        HttpStatusCode bankStatus, string bankBody, HttpStatusCode expectedStatus)
    {
        // Arrange
        using var bank = new StubBankHandler(bankStatus, bankBody);
        using var application = CreateApplicationWithBank(bank);
        using var client = application.CreateClient();
        var request = CreateValidRequest();

        // Act
        using var response = await client.PostAsJsonAsync("/api/payments", request);

        // Assert
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal(1, bank.RequestCount);
    }

    private static async Task<PaymentResponse> ReadMaskedPayment(HttpResponseMessage response)
    {
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(json.TryGetProperty("cardNumber", out _));
        Assert.False(json.TryGetProperty("cvv", out _));
        return Assert.IsType<PaymentResponse>(json.Deserialize<PaymentResponse>(new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }

    private static WebApplicationFactory<PaymentsController> CreateApplicationWithBank(HttpMessageHandler bank)
    {
        return new WebApplicationFactory<PaymentsController>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.AddHttpClient<IBankHttpService, BankHttpService>()
                        .ConfigurePrimaryHttpMessageHandler(() => bank);
                });
            });
    }

    private static PaymentRequest CreateValidRequest()
    {
        return new PaymentRequest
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
