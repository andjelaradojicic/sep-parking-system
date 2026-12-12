using Bank.Api.Mobile;
using Microsoft.AspNetCore.Mvc;

namespace Bank.Api.Controllers;

[ApiController]
[Route("api/mobile/auth")]
public sealed class MobileAuthController(MobileAccountService accounts) : ControllerBase
{
    [HttpPost("login")]
    public Task<MobileLoginResponse> Login(MobileLoginRequest request, CancellationToken ct) =>
        accounts.LoginAsync(request, ct);
}
