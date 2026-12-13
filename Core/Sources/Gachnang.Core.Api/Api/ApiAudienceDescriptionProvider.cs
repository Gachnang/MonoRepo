using Gachnang.Core.Api.Extensions;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.Logging;

namespace Gachnang.Core.Api;

/// <summary>
///     Defines a contract for specifying <see cref="ApiDescription" /> instances by adding support for
///     <see cref="ApiAudience" />.
///     <para>
///         It is responsible for duplicating endpoints that have multiple audiences defined and replacing the route
///         parameter.
///     </para>
/// </summary>
internal sealed class ApiAudienceDescriptionProvider : IApiDescriptionProvider
{
    private readonly ILogger<ApiAudienceDescriptionProvider> _logger;
    private readonly OpenApiDocumentNameProvider _openApiDocumentNameProvider;

    public ApiAudienceDescriptionProvider(
        OpenApiDocumentNameProvider openApiDocumentNameProvider,
        ILogger<ApiAudienceDescriptionProvider> logger)
    {
        _openApiDocumentNameProvider = openApiDocumentNameProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public void OnProvidersExecuting(ApiDescriptionProviderContext context) { }

    /// <inheritdoc />
    public void OnProvidersExecuted(ApiDescriptionProviderContext context)
    {
        if (context.Results.Count == 0)
        {
            return;
        }

        List<ApiDescription> newResults = CreateNewResults(context);

        // validate that no double routes are defined by this
        List<IGrouping<(string? GroupName, string? HttpMethod, string? RelativePath), ApiDescription>> doubles
            = newResults.GroupBy(x => (x.GroupName, x.HttpMethod, x.RelativePath)).Where(x => x.Count() > 1).ToList();

        foreach (IGrouping<(string? GroupName, string? HttpMethod, string? RelativePath), ApiDescription> d in doubles)
        {
            _logger.LogError(
                """
                Endpoint in group {EndpointGroupName} with method {EndpointHttpMethod} and path {EndpointRelativePath} seems to be defined multiple times. 
                This may result in a "Microsoft.AspNetCore.Routing.Matching.AmbiguousMatchException" when the endpoint is called.
                Otherwise the configuration of ApiAudience and ApiVersion are wrongfully.
                """,
                d.Key.GroupName,
                d.Key.HttpMethod,
                d.Key.RelativePath);
        }

        // replace results
        context.Results.Clear();
        foreach (ApiDescription result in newResults
                     .OrderBy(d => d.GroupName, StringComparer.OrdinalIgnoreCase)
                     .ThenBy(d => d.RelativePath, StringComparer.OrdinalIgnoreCase)
                     .ThenBy(d => d.HttpMethod, StringComparer.OrdinalIgnoreCase))
        {
            context.Results.Add(result);
        }
    }

    /// <inheritdoc />
    public int Order => 0;

#pragma warning disable MA0051 // Method is too long, but splitting it more would reduce readability
    private List<ApiDescription> CreateNewResults(ApiDescriptionProviderContext context)
#pragma warning restore MA0051
    {
        // we may duplicate endpoints and modify them, so create a new list
        List<ApiDescription> newResults = new(context.Results.Count);
        foreach (ApiDescription apiDescription in context.Results)
        {
            // find all ApiAudience attributes on the endpoint (Should be added by EndpointRouteBuilderExtensions.HasApiAudience)
            List<ApiAudience> apiAudiences
                = apiDescription.ActionDescriptor.EndpointMetadata.OfType<ApiAudience>().ToList();

            if (apiAudiences.Count == 0)
            {
                // no audiences, just add the original, we don't change it
                newResults.Add(apiDescription);
                continue;
            }

            foreach (ApiAudience apiAudience in apiAudiences)
            {
                string apiAudienceString = apiAudience.ToStringFast().ToLowerInvariant();

                // create a clone of the original
                ApiDescription newApiDescription = CloneApiDescription(apiDescription);

                // populate parameter
                newApiDescription.SetProperty(apiAudience);

                // Log a warning if the API version is not in the list of known API versions
                if (!_openApiDocumentNameProvider.ApiAudiences.Contains(apiAudience))
                {
                    _logger.LogWarning(
                        "ApiDescription for \"{ApiDescriptionRelativePath}\" has the API-Audience \"{ApiAudience}\" defined which is not registered as OpenApi-Document",
                        apiDescription.RelativePath,
                        apiAudience.ToString());
                }

                // find route parameter being our ApiAudience
                if (newApiDescription.RelativePath is not null)
                {
                    RoutePattern routePattern = RoutePatternFactory.Parse(newApiDescription.RelativePath);

                    foreach (RoutePatternParameterPart parameter in routePattern.Parameters)
                    {
                        foreach (RoutePatternParameterPolicyReference policy in parameter.ParameterPolicies)
                        {
                            if (!ApiConsts.ApiAudienceConstraint.Equals(policy.Content, StringComparison.Ordinal))
                            {
                                continue;
                            }

                            // route parameter found, replace it with the actual value
                            string token = $"{{{parameter.Name}:{policy.Content}}}";
                            newApiDescription.RelativePath = newApiDescription.RelativePath.Replace(
                                token,
                                apiAudienceString,
                                StringComparison.Ordinal);

                            // we don't break the loop here, in case there are multiple parameters of this type
                        }
                    }
                }

                // apply new group name based on audience and version
                string apiVersion = ApiConsts.ApiVersion1;
                if (newApiDescription.Properties.TryGetValue(ApiConsts.ApiVersionPrefix, out object? value) &&
                    value is string v)
                {
                    apiVersion = v;
                }

                newApiDescription.GroupName = OpenApiDocumentNameProvider.GetDocumentName(apiAudience, apiVersion);

                // add to new result
                newResults.Add(newApiDescription);
            }
        }

        return newResults;
    }

    private static ApiDescription CloneApiDescription(ApiDescription apiDescription)
    {
        ApiDescription clone = new()
        {
            ActionDescriptor = apiDescription.ActionDescriptor,
            GroupName = apiDescription.GroupName,
            HttpMethod = apiDescription.HttpMethod,
            RelativePath = apiDescription.RelativePath,
        };

        foreach (KeyValuePair<object, object> property in apiDescription.Properties)
        {
            clone.Properties.Add(property);
        }

        CloneList(apiDescription.ParameterDescriptions, clone.ParameterDescriptions, CloneApiParameterDescription);
        CloneList(apiDescription.SupportedRequestFormats, clone.SupportedRequestFormats, CloneApiRequestFormat);
        CloneList(apiDescription.SupportedResponseTypes, clone.SupportedResponseTypes, CloneApiResponseType);

        return clone;
    }

    private static ApiParameterDescription CloneApiParameterDescription(ApiParameterDescription parameterDescription)
    {
        return new()
        {
            BindingInfo = parameterDescription.BindingInfo,
            IsRequired = parameterDescription.IsRequired,
            DefaultValue = parameterDescription.DefaultValue,
            ModelMetadata = parameterDescription.ModelMetadata,
            Name = parameterDescription.Name,
            ParameterDescriptor = parameterDescription.ParameterDescriptor,
            RouteInfo = parameterDescription.RouteInfo,
            Source = parameterDescription.Source,
            Type = parameterDescription.Type,
        };
    }

    private static ApiRequestFormat CloneApiRequestFormat(ApiRequestFormat requestFormat)
    {
        return new() { Formatter = requestFormat.Formatter, MediaType = requestFormat.MediaType };
    }

    private static ApiResponseType CloneApiResponseType(ApiResponseType responseType)
    {
        ApiResponseType clone = new()
        {
            Description = responseType.Description,
            IsDefaultResponse = responseType.IsDefaultResponse,
            ModelMetadata = responseType.ModelMetadata,
            StatusCode = responseType.StatusCode,
            Type = responseType.Type,
        };

        CloneList(responseType.ApiResponseFormats, clone.ApiResponseFormats, CloneApiResponseFormat);

        return clone;
    }

    private static ApiResponseFormat CloneApiResponseFormat(ApiResponseFormat responseFormat)
    {
        return new() { Formatter = responseFormat.Formatter, MediaType = responseFormat.MediaType };
    }

    private static void CloneList<T>(IList<T> source, IList<T> destintation, Func<T, T> clone)
    {
        for (int i = 0; i < source.Count; i++)
        {
            destintation.Add(clone(source[i]));
        }
    }
}
