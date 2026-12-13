using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace Gachnang.Core.OpenApiTransformers;

/// <summary>
///     Adds parameter for language based on
///     <see cref="Microsoft.AspNetCore.Localization.RequestLocalizationMiddleware" />.
/// </summary>
internal sealed class RequestLocalizationTransformer : IOpenApiOperationTransformer, IDisposable
{
    public const string RequestLocalizationMarker = nameof(RequestLocalizationMarker);

    private readonly IDisposable? _optionsListener;

    public RequestLocalizationTransformer(IOptionsMonitor<RequestLocalizationOptions> options)
    {
        _optionsListener = options.OnChange(LoadOptions);
        LoadOptions(options.CurrentValue);
    }

    [MemberNotNullWhen(true, nameof(QueryStringKey), nameof(OpenApiParameter))]
    private bool OptionsLoaded { get; set; }

    private OpenApiParameter? OpenApiParameter { get; set; }
    private string? QueryStringKey { get; set; }

    /// <inheritdoc />
    public void Dispose()
    {
        _optionsListener?.Dispose();
    }

    /// <inheritdoc />
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        if (!OptionsLoaded)
        {
            return Task.CompletedTask;
        }

        IList<object> metadata = context.Description.ActionDescriptor.EndpointMetadata;
        if (!metadata.Any(m =>
                m is string marker && marker.Equals(RequestLocalizationMarker, StringComparison.Ordinal)))
        {
            return Task.CompletedTask;
        }

        operation.Parameters ??= new List<IOpenApiParameter>();
        if (operation.Parameters.Any(p => p.Name != null && p.Name.Equals(QueryStringKey, StringComparison.Ordinal)))
        {
            return Task.CompletedTask;
        }

        operation.Parameters.Add(OpenApiParameter);

        return Task.CompletedTask;
    }

    private void LoadOptions(RequestLocalizationOptions requestLocalizationOptions, string? s = null)
    {
        QueryStringRequestCultureProvider? provider = requestLocalizationOptions
            .RequestCultureProviders.OfType<QueryStringRequestCultureProvider>()
            .FirstOrDefault();
        if (provider == null)
        {
            return;
        }

        QueryStringKey = provider.QueryStringKey;
        OpenApiParameter = new()
        {
            Name = QueryStringKey,
            In = ParameterLocation.Query,
            Description = "Specifies the culture for the response.",
            Required = false,
            Schema = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Enum = requestLocalizationOptions
                    .SupportedCultures?.Select(c => c.TwoLetterISOLanguageName)
                    .Select(v => JsonValue.Create(v))
                    .Cast<JsonNode>()
                    .ToList(),
            },
        };

        OptionsLoaded = true;
    }
}
