using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Psp.Api.Data;
using Sep.Shared.Errors;

namespace Psp.Api.Auth;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class AllowWhilePasswordChangeRequiredAttribute : Attribute;

public sealed class PasswordChangeRequiredFilter(PspDbContext db) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var user = context.HttpContext.User;
        var exempt = context.ActionDescriptor.EndpointMetadata.OfType<AllowWhilePasswordChangeRequiredAttribute>().Any();

        if (user.IsInRole(Roles.Merchant) && !exempt)
        {
            var merchantId = Guid.Parse(user.FindFirst("sub")!.Value);
            var mustChange = await db.Merchants
                .Where(m => m.Id == merchantId)
                .Select(m => m.MustChangePassword)
                .FirstOrDefaultAsync(context.HttpContext.RequestAborted);

            if (mustChange)
                throw new DomainException(403, "PASSWORD_CHANGE_REQUIRED",
                    "The password must be changed before using this endpoint.");
        }

        await next();
    }
}
