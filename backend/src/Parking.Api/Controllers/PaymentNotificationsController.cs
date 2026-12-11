using Microsoft.AspNetCore.Mvc;
using Parking.Api.Contracts;
using Parking.Api.Services;
using Sep.Shared.Security;

namespace Parking.Api.Controllers;

[ApiController]
[Route("api/payments/psp-notification")]
[RequireHmac("Psp:NotificationSecret")]
public sealed class PaymentNotificationsController(PaymentNotificationService notifications) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Receive(PspNotificationRequest request, CancellationToken ct)
    {
        await notifications.ProcessAsync(request, ct);
        return Ok();
    }
}
