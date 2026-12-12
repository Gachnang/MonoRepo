using Microsoft.AspNetCore.Mvc;

namespace Gachnang.Gateway.OpenApi;

internal static class OpenApiEndpoints
{
    public static IEndpointRouteBuilder MapOpenApi(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/openapi/{documentName}", GetOpenApiDocumentJsonAsync);

        return endpoints;
    }

    private static async Task<IResult> GetOpenApiDocumentJsonAsync(
        [FromRoute] string documentName,
        [FromServices] OpenApiService openApiService,
        HttpContext httpContext,
        CancellationToken cancellationToken = default)
    {
        string openApiDocument = await openApiService.GetOpenApiDocumentJsonAsync(
            documentName,
            openApiDocument =>
            {
                // replace server with gateway
                openApiDocument.Servers =
                    [new() { Url = $"{httpContext.Request.Scheme}://{httpContext.Request.Host}" }];
            },
            cancellationToken);

        return Results.Content(openApiDocument, "application/json");
    }
}
