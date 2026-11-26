using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

using PaymentGateway.Api.Http;
using PaymentGateway.Api.Http.Bank;
using PaymentGateway.Api.Repositories;
using PaymentGateway.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<IPaymentsRepository, PaymentsRepository>();

builder.Services.AddScoped<IPaymentService, PaymentService>();

builder.Services.AddHttpClient<IBankHttpService, BankHttpService>(client =>
{
    var baseUrl = builder.Configuration["Bank:BaseUrl"]
        ?? throw new InvalidOperationException("Bank:BaseUrl must be configured.");

    client.BaseAddress = new Uri(baseUrl);
    client.Timeout = TimeSpan.FromSeconds(5);
})
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

var bankHealthClient = new HttpClient
{
    BaseAddress = new Uri(builder.Configuration["Bank:BaseUrl"]
        ?? throw new InvalidOperationException("Bank:BaseUrl must be configured.")),
    Timeout = TimeSpan.FromSeconds(2)
};

builder.Services.AddHealthChecks()
    .AddAsyncCheck("bank", async () =>
    {
        try
        {
            using var response = await bankHealthClient.GetAsync("/");
            return HealthCheckResult.Healthy();
        }
        catch (Exception e)
        {
            return HealthCheckResult.Unhealthy(exception: e);
        }
    }, tags: ["ready"]);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseMiddleware<RequestLoggingMiddleware>();

app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });

app.Run();
