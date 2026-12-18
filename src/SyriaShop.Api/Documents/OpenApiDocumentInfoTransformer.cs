using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace SyriaShop.Api.Documents;

public sealed class OpenApiDocumentInfoTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Info.Title = "SyriaShop API";
        document.Info.Description = "E-commerce REST API: catalog, cart, orders. Built with Clean Architecture on .NET 10.";
        document.Info.Version = "1.0";
        document.Info.Contact = new OpenApiContact
        {
            Name = "SyriaShop",
            Url = new Uri("https://github.com/Anasoklah/SyriaShop")
        };

        var bearerScheme = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Enter JWT access token obtained from /api/auth/login"
        };

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = bearerScheme;

        var schemeRef = new OpenApiSecuritySchemeReference("Bearer", document);

        var requirement = new OpenApiSecurityRequirement
        {
            [schemeRef] = new List<string>()
        };

        // Public endpoints must not inherit a document-wide Bearer requirement.
        document.Security = [];
        foreach (var group in context.DescriptionGroups)
        {
            foreach (var description in group.Items)
            {
                var path = "/" + description.RelativePath?.Split('?')[0];
                if (!document.Paths.TryGetValue(path, out var pathItem) || pathItem.Operations is null)
                {
                    continue;
                }

                var operation = pathItem.Operations.FirstOrDefault(p =>
                    string.Equals(p.Key.ToString(), description.HttpMethod, StringComparison.OrdinalIgnoreCase)).Value;
                if (operation is null)
                {
                    continue;
                }

                var metadata = description.ActionDescriptor.EndpointMetadata;
                var isProtected = metadata.OfType<IAuthorizeData>().Any()
                    && !metadata.OfType<IAllowAnonymous>().Any();
                operation.Security = isProtected ? [requirement] : [];
            }
        }

        return Task.CompletedTask;
    }
}
