using Bank.Api.Mobile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Bank.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/mobile/qr")]
public sealed class MobileQrController(QrPaymentService payments) : ControllerBase
{
    [HttpPost("preview")]
    public Task<QrPreviewResponse> Preview(QrPreviewRequest request, CancellationToken ct) =>
        payments.PreviewAsync(request.Payload, ct);

    [HttpPost("pay")]
    public Task<QrPayResponse> Pay(QrPayRequest request, CancellationToken ct) =>
        payments.PayAsync(Guid.Parse(User.FindFirst(JwtRegisteredClaimNames.Sub)!.Value), request.Payload,
            request.Confirm!.Value, ct);
}
