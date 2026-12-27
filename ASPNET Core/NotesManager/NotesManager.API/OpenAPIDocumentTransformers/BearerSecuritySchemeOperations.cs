using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace NotesManager.API.OpenAPIDocumentTransformers
{
    internal sealed class BearerSecuritySchemeOperations : IOpenApiOperationTransformer
    {
        public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
        {
            var metadata = context.Description.ActionDescriptor.EndpointMetadata;

            bool hasAuthorize = metadata.OfType<IAuthorizeData>().Any();
            bool hasAllowAnonymous = metadata.OfType<IAllowAnonymous>().Any();

            bool requiresAuth = hasAuthorize && !hasAllowAnonymous;

            if (!requiresAuth)
            {
                return Task.CompletedTask;
            }

            operation.Security ??= new List<OpenApiSecurityRequirement>();
            operation.Security.Add(
               new OpenApiSecurityRequirement
               {
                   [
                       new OpenApiSecuritySchemeReference(
                           "Bearer",
                           context.Document)
                   ] = new List<string>()
               }
            );

            return Task.CompletedTask;
        }
    }
}
