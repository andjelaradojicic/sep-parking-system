using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Psp.Api.Auth;
using Psp.Api.Contracts;
using Psp.Api.Services;

namespace Psp.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = Roles.SuperAdmin)]
public class AdminController(AdminService admin) : ControllerBase
{
    [HttpGet("merchants")]
    public Task<List<MerchantSummaryResponse>> ListMerchants(CancellationToken ct) =>
        admin.ListMerchantsAsync(ct);

    [HttpPost("merchants")]
    public async Task<ActionResult<CreateMerchantResponse>> CreateMerchant(CreateMerchantRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await admin.CreateMerchantAsync(request, ct));

    [HttpGet("payment-methods")]
    public Task<List<PaymentMethodResponse>> ListPaymentMethods(CancellationToken ct) =>
        admin.ListPaymentMethodsAsync(ct);

    [HttpPut("merchants/{merchantId}/payment-methods")]
    public Task<MerchantSummaryResponse> UpdateSubscription(
        string merchantId, UpdateSubscriptionRequest request, CancellationToken ct) =>
        admin.UpdateSubscriptionAsync(merchantId, request, ct);
}
