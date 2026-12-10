using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace RCLasertag_api.Security
{
    // Giver Swagger en "Authorize"-knap, hvor man kan indsætte sit token fra login,
    // og en hængelås på de endpoints, der bruger tokenet
    public class OpenApiLogin : IOpenApiDocumentTransformer, IOpenApiOperationTransformer
    {
        private const string SchemeName = "Bearer";

        public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
        {
            document.Info.Title = "RCLaserTag API";
            document.AddComponent<IOpenApiSecurityScheme>(SchemeName, new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                Description = "Log ind med POST /api/auth/login, og indsæt token fra svaret her."
            });
            return Task.CompletedTask;
        }

        public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
        {
            var requiresLogin = context.Description.ActionDescriptor.EndpointMetadata.OfType<IAuthorizeData>().Any();
            var readsToken = context.Description.ParameterDescriptions.Any(p => p.Name == "Authorization");
            if (!requiresLogin && !readsToken) return Task.CompletedTask;

            operation.Security =
            [
                new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(SchemeName, context.Document)] = [] }
            ];
            return Task.CompletedTask;
        }
    }
}
