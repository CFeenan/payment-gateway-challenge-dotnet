using PaymentGateway.Api.Application.Models;
using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Application.Interfaces;

public interface IBankService
{
    Task<PaymentStatus> AuthorizeAsync(PaymentDetails details, CancellationToken cancellationToken);
}
