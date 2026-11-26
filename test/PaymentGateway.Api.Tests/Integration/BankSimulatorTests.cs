using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

using Microsoft.AspNetCore.Mvc.Testing;

using PaymentGateway.Api.Controllers.Models;
using PaymentGateway.Api.Controllers;
using Xunit;

namespace PaymentGateway.Api.Tests.Integration;

public class BankSimulatorTests
{
    [Theory]
    [InlineData("2222405343240123", "Authorized", "0123")]
    [InlineData("2222405343240124", "Declined", "0124")]
    public async Task RetrievesPaymentsProcessedByTheBank(
        string cardNumber, string expectedStatus, string expectedLastFour)
    {
        // Arrange
        using var webApplicationFactory = new WebApplicationFactory<PaymentsController>();
        using var client = webApplicationFactory.CreateClient();
        var request = CreateRequest(cardNumber);

        // Act
        using var postResponse = await client.PostAsJsonAsync("/api/payments", request);
        postResponse.EnsureSuccessStatusCode();
        var postBody = await postResponse.Content.ReadAsStringAsync();
        using var postJson = JsonDocument.Parse(postBody);
        var payment = postJson.RootElement;
        var paymentId = payment.GetProperty("id").GetGuid();

        using var getResponse = await client.GetAsync($"/api/payments/{paymentId}");
        var getBody = await getResponse.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.OK, postResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.NotEqual(Guid.Empty, paymentId);
        Assert.Equal(expectedStatus, payment.GetProperty("status").GetString());
        Assert.Equal(expectedLastFour, payment.GetProperty("cardNumberLastFour").GetString());
        Assert.Equal(request.ExpiryMonth, payment.GetProperty("expiryMonth").GetInt32());
        Assert.Equal(request.ExpiryYear, payment.GetProperty("expiryYear").GetInt32());
        Assert.Equal(request.Currency, payment.GetProperty("currency").GetString());
        Assert.Equal(request.Amount, payment.GetProperty("amount").GetInt32());
        Assert.Equal(7, payment.EnumerateObject().Count());
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(postBody), JsonNode.Parse(getBody)));
    }

    [Fact]
    public async Task ReturnsServiceUnavailableWhenTheBankIsUnavailable()
    {
        // Arrange
        using var webApplicationFactory = new WebApplicationFactory<PaymentsController>();
        using var client = webApplicationFactory.CreateClient();
        var request = CreateRequest("2222405343240120");

        // Act
        using var response = await client.PostAsJsonAsync("/api/payments", request);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        // Assert
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(503, problem.RootElement.GetProperty("status").GetInt32());
        Assert.False(problem.RootElement.TryGetProperty("id", out _));
    }

    private static PostPaymentRequest CreateRequest(string cardNumber)
    {
        return new PostPaymentRequest
        {
            CardNumber = cardNumber,
            ExpiryMonth = 4,
            ExpiryYear = DateTimeOffset.UtcNow.Year + 1,
            Currency = "GBP",
            Amount = 100,
            Cvv = "012"
        };
    }
}
