using System.Text.Json.Serialization;

namespace PaymentGateway.Api.Controllers.Models;

public class PostPaymentRequest
{
    public string CardNumber { get; set; } = string.Empty;
    public int ExpiryMonth { get; set; }
    public int ExpiryYear { get; set; }
    public string Currency { get; set; } = string.Empty;

    [JsonNumberHandling(JsonNumberHandling.Strict)]
    public int? Amount { get; set; }

    public string Cvv { get; set; } = string.Empty;
}
