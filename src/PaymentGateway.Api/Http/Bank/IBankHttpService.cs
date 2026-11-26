using PaymentGateway.Api.Domain;
using PaymentGateway.Api.Services;

namespace PaymentGateway.Api.Http.Bank;

public interface IBankHttpService
{
    Task<PaymentStatus> AuthorizeAsync(PaymentDetails details, CancellationToken cancellationToken);
}
