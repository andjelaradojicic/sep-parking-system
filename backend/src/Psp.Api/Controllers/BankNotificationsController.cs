using Microsoft.AspNetCore.Mvc;
using Psp.Api.Contracts;
using Psp.Api.Services;
using Sep.Shared.Security;

namespace Psp.Api.Controllers;

[ApiController]
[Route("api/bank-notifications")]
[RequireHmac("Bank:HmacSecret")]
public class BankNotificationsController(BankNotificationService notifications) : ControllerBase
{
    [HttpPost]
    public async Task<BankNotificationResponse> Receive(BankNotificationRequest request, CancellationToken ct)
    {
        await notifications.ProcessAsync(request, ct);
        return new BankNotificationResponse(true);
    }
}
