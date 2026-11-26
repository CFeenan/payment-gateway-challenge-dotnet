using System.Net;
using System.Text;

namespace PaymentGateway.Api.Tests.Stubs;

internal sealed class StubBankHandler(HttpStatusCode statusCode, string body = "") : HttpMessageHandler
{
    public int RequestCount { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RequestCount++;
        var response = new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };

        return Task.FromResult(response);
    }
}
