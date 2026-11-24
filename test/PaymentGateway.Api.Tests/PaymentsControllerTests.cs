using System.Net;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

using PaymentGateway.Api.Application.Interfaces;
using PaymentGateway.Api.Controllers;
using PaymentGateway.Api.Domain;
using PaymentGateway.Api.Models.Responses;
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
}
