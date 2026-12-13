using Bank.Api.Cards;
using Microsoft.AspNetCore.Mvc;
using Sep.Shared.Security;

namespace Bank.Api.Controllers;

[ApiController]
[Route("api/payment-requests")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PaymentRequestsController(PaymentRequestService payments, CardPaymentService authorization) : ControllerBase
{
    [HttpPost]
    [RequireHmac("Bank:HmacSecret")]
    [ProducesResponseType<CreatePaymentRequestResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<CreatePaymentRequestResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CreatePaymentRequestResponse>> Create(CreatePaymentRequest input, CancellationToken ct)
    {
        var (response, created) = await payments.CreateAsync(input, ct);
        if (created) return CreatedAtAction(nameof(GetForm), new { paymentId = response.PaymentId }, response);
        return Ok(response);
    }

    [HttpGet("status")]
    [RequireHmac("Bank:HmacSecret")]
    public Task<PaymentRequestStatusResponse> GetStatus([FromQuery] PaymentRequestLookup lookup, CancellationToken ct) =>
        payments.GetStatusAsync(lookup, ct);

    [HttpGet("{paymentId:guid}")]
    [ProducesResponseType(StatusCodes.Status410Gone)]
    public Task<PaymentFormResponse> GetForm(Guid paymentId, CancellationToken ct) =>
        payments.GetFormAsync(paymentId, ct);

    [HttpPost("{paymentId:guid}/pay")]
    [RequestSizeLimit(4096)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status410Gone)]
    public Task<CardPaymentResponse> Pay(Guid paymentId, CardPaymentInput input, CancellationToken ct) =>
        authorization.PayAsync(paymentId, input, ct);
}
