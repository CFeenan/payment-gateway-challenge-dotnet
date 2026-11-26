namespace PaymentGateway.Api.Http;

public sealed class RequestLoggingMiddleware(RequestDelegate next)
{
    private const string HeaderName = "X-Correlation-Id";

    public async Task InvokeAsync(HttpContext context, ILogger<RequestLoggingMiddleware> logger)
    {
        var correlationId = context.Request.Headers[HeaderName]
                                .FirstOrDefault(id => !string.IsNullOrWhiteSpace(id)) ?? Guid.NewGuid().ToString();

        context.Response.Headers[HeaderName] = correlationId;

        using var scope = logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId });
        await next(context);
    }
}
