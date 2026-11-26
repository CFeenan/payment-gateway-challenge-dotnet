using System.Net;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

using PaymentGateway.Api.Domain;
using PaymentGateway.Api.Http.Bank;
using PaymentGateway.Api.Services;

using Xunit;

namespace PaymentGateway.Api.Tests.Integration;

public class BankSimulatorTests: IDisposable
{
  private readonly HttpClient _client;
  private readonly BankHttpService _sut;

  public BankSimulatorTests()
  {
      _client = new HttpClient() { BaseAddress = new Uri("http://localhost:8080/") };
      
      _sut = new BankHttpService(_client, NullLogger<BankHttpService>.Instance);
  }

  public void Dispose()
  {
      _client.Dispose();
  }
  
  [Theory]
  [InlineData("2222405343248877", PaymentStatus.Authorized)]
  [InlineData("2222405343248878", PaymentStatus.Declined)]
  public async Task AuthorizeAsync_ValidRequest_ReturnsExpected(string cardNumber, PaymentStatus expectedStatus)
  {
      //Arrange
      var paymentDetails = new PaymentDetails
      {
          CardNumber = cardNumber,
          ExpiryMonth = 04,
          ExpiryYear = 2027,
          Currency = "GBP",
          Amount = 0,
          Cvv = "123"
      };

      //Act
      var result = await _sut.AuthorizeAsync(paymentDetails, CancellationToken.None);

      //Assert
      Assert.Equal(expectedStatus, result);
  }

  [Fact]
  public async Task AuthorizeAsync_BankUnavailable_BadGateway_ThrowsBankUnavailableException()
  {
      //Arrange
      var paymentDetails = new PaymentDetails
      {
          CardNumber = "2222405343248870",
          ExpiryMonth = 04,
          ExpiryYear = 2027,
          Currency = "GBP",
          Amount = 0,
          Cvv = "123"
      };
      
      //Act
      //Assert
      await Assert.ThrowsAsync<BankUnavailableException>(() =>
          _sut.AuthorizeAsync(paymentDetails, CancellationToken.None));
  }

  [Fact]
  public async Task AuthorizeAsync_MissingPaymentInfo_BadRequest_ThrowsInvalidBankException()
  {
      var paymentDetails = new PaymentDetails
      {
          CardNumber = "bad_card_number",
          ExpiryMonth = 04,
          ExpiryYear = 2027,
          Currency = "GBP",
          Amount = 0,
          Cvv = "123"
      };

      //Act
      //Assert
      await Assert.ThrowsAsync<InvalidBankResponseException>(() =>
          _sut.AuthorizeAsync(paymentDetails, CancellationToken.None));
  }
}
