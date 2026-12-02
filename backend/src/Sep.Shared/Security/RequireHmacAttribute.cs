using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sep.Shared.Errors;

namespace Sep.Shared.Security;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireHmacAttribute(string secretConfigKey) : Attribute, IAsyncResourceFilter
{
    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var http = context.HttpContext;
        var secret = http.RequestServices.GetRequiredService<IConfiguration>()[secretConfigKey]
            ?? throw new InvalidOperationException($"Missing configuration value '{secretConfigKey}'.");

        http.Request.EnableBuffering();
        using var body = new MemoryStream();
        await http.Request.Body.CopyToAsync(body, http.RequestAborted);
        http.Request.Body.Position = 0;

        var result = HmacVerifier.Verify(
            secret,
            http.Request.Headers[HmacSignature.TimestampHeader],
            http.Request.Headers[HmacSignature.SignatureHeader],
            http.Request.Method,
            http.Request.GetEncodedPathAndQuery(),
            body.ToArray(),
            DateTimeOffset.UtcNow);

        if (result != HmacVerificationResult.Valid)
        {
            var code = result switch
            {
                HmacVerificationResult.Missing => "SIGNATURE_MISSING",
                HmacVerificationResult.Expired => "SIGNATURE_EXPIRED",
                _ => "SIGNATURE_INVALID",
            };
            throw new DomainException(401, code, "Request signature verification failed.");
        }

        await next();
    }
}
