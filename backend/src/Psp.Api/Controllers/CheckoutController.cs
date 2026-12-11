using Microsoft.AspNetCore.Mvc;
using Psp.Api.Contracts;
using Psp.Api.Services;

namespace Psp.Api.Controllers;

[ApiController]
[Route("api/checkout")]
public class CheckoutController(CheckoutService checkout) : ControllerBase
{
    [HttpGet("{transactionId:guid}")]
    public Task<CheckoutResponse> Get(Guid transactionId, CancellationToken ct) =>
        checkout.GetAsync(transactionId, ct);

    [HttpGet("{transactionId:guid}/status")]
    public Task<CheckoutStatusResponse> GetStatus(Guid transactionId, CancellationToken ct) =>
        checkout.GetStatusAsync(transactionId, ct);

    [HttpPost("{transactionId:guid}/card")]
    public Task<CardCheckoutResponse> StartCard(Guid transactionId, CancellationToken ct) =>
        checkout.StartCardAsync(transactionId, ct);

    [HttpPost("{transactionId:guid}/qr")]
    public Task<QrCheckoutResponse> StartQr(Guid transactionId, CancellationToken ct) =>
        checkout.StartQrAsync(transactionId, ct);

    [HttpGet("{transactionId:guid}/result")]
    public Task<CheckoutStatusResponse> GetResult(Guid transactionId, CancellationToken ct) =>
        checkout.GetStatusAsync(transactionId, ct);
}
