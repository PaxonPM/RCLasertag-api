using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace RCLasertag_api.Security
{
    // Giver Swagger en "Authorize"-knap, hvor man kan indsætte sit token fra login
    public class OpenApiLogin : IOpenApiDocumentTransformer
    {
        private const string SchemeName = "Bearer";

        public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
        {
            document.AddComponent<IOpenApiSecurityScheme>(SchemeName, new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                Description = "Log ind med POST /api/auth/login, og indsæt token fra svaret her."
            });
            document.Security =
            [
                new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(SchemeName, document)] = [] }
            ];
            return Task.CompletedTask;
        }
    }
}
