using Microsoft.AspNetCore.Mvc;

using PaymentGateway.Api.Application.Exceptions;
using PaymentGateway.Api.Application.Services;
using PaymentGateway.Api.Extensions;
using PaymentGateway.Api.Models.Requests;
using PaymentGateway.Api.Models.Responses;
using PaymentGateway.Api.Validators;

namespace PaymentGateway.Api.Controllers;

[ApiController]
[Route("api/payments")]
public class PaymentsController : ControllerBase
{
    private readonly PaymentService _paymentService;

    public PaymentsController(PaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [HttpPost]
    public async Task<ActionResult<PaymentResponse>> ProcessPaymentAsync(
        PostPaymentRequest request, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var errors = PaymentRequestValidator.Validate(request, today);

        if (errors.Count > 0)
        {
            return ValidationProblem(new ValidationProblemDetails(errors));
        }

        var details = request.ToPaymentDetails();
        try
        {
            var payment = await _paymentService.ProcessPaymentAsync(details, cancellationToken);
            var response = payment.ToPaymentResponse();
            return Ok(response);
        }
        catch (BankUnavailableException)
        {
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable);
        }
        catch (InvalidBankResponseException)
        {
            return Problem(statusCode: StatusCodes.Status502BadGateway);
        }
    }

    [HttpGet("{id:guid}")]
    public ActionResult<PaymentResponse> GetPayment(Guid id)
    {
        var payment = _paymentService.GetPayment(id);

        if (payment is null)
        {
            return NotFound();
        }

        var response = payment.ToPaymentResponse();
        return Ok(response);
    }
}
