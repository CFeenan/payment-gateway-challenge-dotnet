using Microsoft.AspNetCore.Mvc;

using PaymentGateway.Api.Application.Services;
using PaymentGateway.Api.Extensions;
using PaymentGateway.Api.Models.Requests;
using PaymentGateway.Api.Models.Responses;
using PaymentGateway.Api.Services;

namespace PaymentGateway.Api.Controllers;

[ApiController]
[Route("api/payments")]
public class PaymentsController : ControllerBase
{
    private readonly PaymentService _paymentService;
    private readonly PaymentsRepository _paymentsRepository;

    public PaymentsController(PaymentService paymentService, PaymentsRepository paymentsRepository)
    {
        _paymentService = paymentService;
        _paymentsRepository = paymentsRepository;
    }

    [HttpPost]
    public async Task<ActionResult<PaymentResponse>> ProcessPaymentAsync(
        PostPaymentRequest request, CancellationToken cancellationToken)
    {
        var details = request.ToPaymentDetails();
        var payment = await _paymentService.ProcessPaymentAsync(details, cancellationToken);

        return Ok(payment.ToPaymentResponse());
    }

    [HttpGet("{id:guid}")]
    public ActionResult<PostPaymentResponse> GetPayment(Guid id)
    {
        var payment = _paymentsRepository.Get(id);
        if (payment is null)
        {
            return NotFound();
        }

        return Ok(payment);
    }
}
