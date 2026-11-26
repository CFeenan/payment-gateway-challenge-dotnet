using Microsoft.AspNetCore.Mvc;

using PaymentGateway.Api.Controllers.Models;
using PaymentGateway.Api.Extensions;
using PaymentGateway.Api.Http.Bank;
using PaymentGateway.Api.Services;
using PaymentGateway.Api.Validators;

namespace PaymentGateway.Api.Controllers;

[ApiController]
[Route("api/payments")]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;

    public PaymentsController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [HttpPost]
    [ProducesDefaultResponseType]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<PaymentResponse>> ProcessPaymentAsync(
        PaymentRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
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
            var payment = await _paymentService.ProcessPaymentAsync(details, idempotencyKey, cancellationToken);
            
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
        catch (PaymentInProgressException)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict);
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
