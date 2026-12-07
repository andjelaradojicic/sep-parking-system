using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Psp.Api.OpenApi;

public sealed class BearerSecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    private const string BearerScheme = "Bearer";

    private static readonly string[] ProtectedPrefixes =
        ["/api/auth/merchant/change-password", "/api/admin", "/api/merchant"];

    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken ct)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[BearerScheme] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
        };

        var requirement = new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(BearerScheme, document)] = [],
        };
        foreach (var path in document.Paths.Where(p => ProtectedPrefixes.Any(prefix => p.Key.StartsWith(prefix))))
            foreach (var operation in path.Value.Operations!.Values)
                (operation.Security ??= []).Add(requirement);

        return Task.CompletedTask;
    }
}
