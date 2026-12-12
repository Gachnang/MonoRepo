using System.Diagnostics.CodeAnalysis;

namespace Gachnang.Core.Api;

/// <summary>
///     Specifies a response type using a generic argument along with status code and content types produced by the
///     annotated endpoint.
///     <para>
///         Adds a call to <c>Microsoft.AspNetCore.Http.OpenApiRouteHandlerBuilderExtensions.Produces{TBuilder}</c> on
///         the endpoint.
///     </para>
/// </summary>
/// <typeparam name="TResponse">The CLR type of the response body.</typeparam>
[AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = true)]
[SuppressMessage(
    "ReSharper",
    "UnusedAutoPropertyAccessor.Global",
    Justification
        = "The EndpointGenerator source generator reads this attribute through AttributeData constructor arguments (AbstractsAttributes.GetProducesAttribute); the properties expose the constructor values in the standard attribute pattern and are never invoked from code.")]
public sealed class ProducesResponseAttribute<TResponse> : Attribute
{
    /// <summary>Initializes a new instance of the generic Produces attribute class.</summary>
    /// <param name="statusCode">The HTTP status code returned by the endpoint.</param>
    /// <param name="contentType">The primary content type produced by the endpoint.</param>
    /// <param name="additionalContentTypes">Additional content types produced by the endpoint.</param>
    public ProducesResponseAttribute(
        int statusCode = 200,
        string? contentType = null,
        params string[] additionalContentTypes)
    {
        StatusCode = statusCode;
        ContentType = contentType;
        AdditionalContentTypes = additionalContentTypes;
    }

    /// <summary>Gets the response type produced by the endpoint.</summary>
    public Type Type => typeof(TResponse);

    /// <summary>Gets the HTTP status code returned by the endpoint.</summary>
    public int StatusCode { get; }

    /// <summary>Gets the primary content type produced by the endpoint.</summary>
    public string? ContentType { get; }

    /// <summary>Gets the additional content types produced by the endpoint.</summary>
    public string[] AdditionalContentTypes { get; }
}
