using Bank.Api.Mobile;
using Microsoft.AspNetCore.Mvc;
using Sep.Shared.Security;

namespace Bank.Api.Controllers;

[ApiController]
[Route("api/qr-payments")]
public sealed class QrPaymentsController(QrPaymentService payments) : ControllerBase
{
    [HttpGet("{reference}")]
    [RequireHmac("Bank:HmacSecret")]
    public Task<QrPaymentStatusResponse> Get(string reference, CancellationToken ct) =>
        payments.GetStatusAsync(reference, ct);
}
