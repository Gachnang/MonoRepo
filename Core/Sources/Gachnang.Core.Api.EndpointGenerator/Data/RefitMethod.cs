using Gachnang.Core.Api.EndpointGeneration.XmlComments;
using Microsoft.CodeAnalysis;

namespace Gachnang.Core.Api.EndpointGeneration.Data;

internal sealed class RefitMethod
{
    public RefitMethod(
        IMethodSymbol methodSymbol,
        HttpMethod httpMethod,
        string? httpMethodPath,
        HashSet<string?> tags,
        INamedTypeSymbol? producesType,
        int producesStatusCode,
        string? producesContentType,
        Dictionary<int, string?> producesProblem,
        Dictionary<int, string?> producesValidationProblem,
        List<RefitParameter> parameters,
        XmlComment? xmlComment,
        IReadOnlyList<string> apiAudiences,
        bool hasLocalization,
        string? acceptsContentType = null,
        bool isMultipart = false)
    {
        MethodSymbol = methodSymbol;
        HttpMethod = httpMethod;
        HttpMethodPath = httpMethodPath;
        Tags = tags;
        ProducesType = producesType;
        ProducesStatusCode = producesStatusCode;
        ProducesContentType = producesContentType;
        ProducesProblem = producesProblem;
        ProducesValidationProblem = producesValidationProblem;
        Parameters = parameters;
        XmlComment = xmlComment;
        ApiAudiences = apiAudiences;
        HasLocalization = hasLocalization;
        AcceptsContentType = acceptsContentType;
        IsMultipart = isMultipart;

        HttpMethodPathParameters = ParseHttpMethodPathParameters(httpMethodPath);
    }

    public IMethodSymbol MethodSymbol { get; }

    public Dictionary<int, string?> ProducesValidationProblem { get; }
    public List<RefitParameter> Parameters { get; }
    public XmlComment? XmlComment { get; }

    public Dictionary<int, string?> ProducesProblem { get; }

    public string? ProducesContentType { get; }

    public int ProducesStatusCode { get; }

    public INamedTypeSymbol? ProducesType { get; }

    public HashSet<string?> Tags { get; }

    public string? HttpMethodPath { get; set; }

    public string[] HttpMethodPathParameters { get; }

    public HttpMethod HttpMethod { get; }

    /// <summary>The content type that this endpoint accepts for request bodies.</summary>
    public string? AcceptsContentType { get; }

    /// <summary>The audiences defined by the <c>MapApiAudience</c> attribute (e.g. "Public", "Private").</summary>
    public IReadOnlyList<string> ApiAudiences { get; }

    /// <summary>Whether the endpoint adds localization support via the <c>HasLocalization</c> attribute.</summary>
    public bool HasLocalization { get; }

    /// <summary>Whether this endpoint expects multipart/form-data content.</summary>
    public bool IsMultipart { get; }

    private static string[] ParseHttpMethodPathParameters(string? httpMethodPath)
    {
        if (string.IsNullOrEmpty(httpMethodPath))
        {
            return Array.Empty<string>();
        }

        List<string> parameters = new();

        bool inParameter = false;
        Span<char> current = stackalloc char[httpMethodPath!.Length];
        int currentPos = 0;
        foreach (char c in httpMethodPath)
        {
            if (c == '{')
            {
                inParameter = true;
                continue;
            }

            if (c == '}')
            {
                // Route templates may carry a constraint or optionality ({id:Guid}, {id?}); only the bare name
                // matches the method parameter, so strip ":constraint" and a trailing "?" before comparing.
                string segment = current.Slice(0, currentPos).ToString();
                int colon = segment.IndexOf(':');
                if (colon >= 0)
                {
                    segment = segment.Substring(0, colon);
                }

                parameters.Add(segment.TrimEnd('?'));
                currentPos = 0;
                inParameter = false;
                continue;
            }

            if (inParameter)
            {
                current[currentPos] = c;
                currentPos++;
            }
        }

        return parameters.ToArray();
    }
}
