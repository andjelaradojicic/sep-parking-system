using Bank.Api.Mobile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Bank.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/mobile/accounts")]
public sealed class MobileAccountsController(MobileAccountService accounts) : ControllerBase
{
    [HttpGet("me")]
    public Task<MobileAccountResponse> Me(CancellationToken ct) =>
        accounts.GetAccountAsync(Guid.Parse(User.FindFirst(JwtRegisteredClaimNames.Sub)!.Value), ct);
}
