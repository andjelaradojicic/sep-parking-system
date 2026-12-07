using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Psp.Api.Auth;
using Psp.Api.Contracts;
using Psp.Api.Services;

namespace Psp.Api.Controllers;

[ApiController]
[Route("api/merchant/me")]
[Authorize(Roles = Roles.Merchant)]
public class MerchantController(MerchantService merchants) : ControllerBase
{
    private Guid MerchantId => Guid.Parse(User.FindFirst("sub")!.Value);

    [HttpGet]
    public Task<MerchantProfileResponse> GetProfile(CancellationToken ct) =>
        merchants.GetProfileAsync(MerchantId, ct);

    [HttpPut("urls")]
    public Task<MerchantProfileResponse> UpdateUrls(UpdateMerchantUrlsRequest request, CancellationToken ct) =>
        merchants.UpdateUrlsAsync(MerchantId, request, ct);

    [HttpGet("payment-methods")]
    public Task<List<MerchantPaymentMethodResponse>> ListPaymentMethods(CancellationToken ct) =>
        merchants.ListPaymentMethodsAsync(MerchantId, ct);

    [HttpPut("payment-methods/{code}")]
    public Task<MerchantPaymentMethodResponse> SetPaymentMethodActive(
        string code, SetPaymentMethodActiveRequest request, CancellationToken ct) =>
        merchants.SetPaymentMethodActiveAsync(MerchantId, code, request.IsActive!.Value, ct);
}
