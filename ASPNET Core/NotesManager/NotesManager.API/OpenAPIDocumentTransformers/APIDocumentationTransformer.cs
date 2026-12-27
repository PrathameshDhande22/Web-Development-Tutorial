using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace NotesManager.API.OpenAPIDocumentTransformers
{
    // Implement the class using the IOpenApiDocumentTransformer to customize the openapi json file
    internal sealed class APIDocumentationTransformer : IOpenApiDocumentTransformer
    {
        // Implement these methods
        public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
        {
            // Adding the title and description
            document.Info = new OpenApiInfo()
            {
                Title = "Notes Manager",
                Contact = new OpenApiContact()
                {
                    Email = "developerprathamesh.coder@gmail.com",
                    Name = "Prathamesh Dhande",
                    Url = new Uri("https://prathameshdhande.com")
                },
                Description = "Managing the application by using API",
                Version = "v1"
            };
            return Task.CompletedTask;
        }
    }
}
