using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Bank.Api.OpenApi;

public sealed class BearerSecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    private const string BearerScheme = "Bearer";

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
        foreach (var path in document.Paths.Where(p =>
                     p.Key.StartsWith("/api/mobile") && !p.Key.StartsWith("/api/mobile/auth")))
            foreach (var operation in path.Value.Operations!.Values)
                (operation.Security ??= []).Add(requirement);

        return Task.CompletedTask;
    }
}
