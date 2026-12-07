using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Psp.Api.Auth;
using Psp.Api.Contracts;
using Psp.Api.Services;

namespace Psp.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AuthService auth) : ControllerBase
{
    [HttpPost("admin/login")]
    public Task<LoginResponse> LoginAdmin(AdminLoginRequest request, CancellationToken ct) =>
        auth.LoginAdminAsync(request, ct);

    [HttpPost("merchant/login")]
    public Task<LoginResponse> LoginMerchant(MerchantLoginRequest request, CancellationToken ct) =>
        auth.LoginMerchantAsync(request, ct);

    [HttpPost("merchant/change-password")]
    [Authorize(Roles = Roles.Merchant)]
    [AllowWhilePasswordChangeRequired]
    public async Task<IActionResult> ChangeMerchantPassword(ChangePasswordRequest request, CancellationToken ct)
    {
        await auth.ChangeMerchantPasswordAsync(Guid.Parse(User.FindFirst("sub")!.Value), request, ct);
        return NoContent();
    }
}
