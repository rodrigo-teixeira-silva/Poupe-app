using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace PoupeApp.Web.Autenticacao;

// Documenta a autenticação por token no OpenAPI: o Swagger UI ganha o botão "Authorize".
// Pegue o token em POST /api/auth/login e cole no botão (só o valor do accessToken).
public sealed class BearerNoSwagger : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            Description = "Token de acesso: faça login em POST /api/auth/login e informe o accessToken."
        };

        document.Security ??= [];
        document.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
        return Task.CompletedTask;
    }
}
