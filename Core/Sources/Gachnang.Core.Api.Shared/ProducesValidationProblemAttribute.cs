using System.Diagnostics.CodeAnalysis;

namespace Gachnang.Core.Api;

/// <summary>Specifies that the endpoint produces a validation problem details payload.</summary>
[AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = true)]
[SuppressMessage(
    "ReSharper",
    "UnusedAutoPropertyAccessor.Global",
    Justification
        = "The EndpointGenerator source generator reads this attribute through AttributeData constructor arguments (CollectProduces); the properties expose the constructor values in the standard attribute pattern and are never invoked from code.")]
public sealed class ProducesValidationProblemAttribute : Attribute
{
    /// <summary>Initializes a new instance of the <see cref="ProducesValidationProblemAttribute" /> class.</summary>
    /// <param name="statusCode">The HTTP status code returned by the endpoint.</param>
    /// <param name="contentType">The primary content type produced by the endpoint.</param>
    public ProducesValidationProblemAttribute(int statusCode = 400, string? contentType = null)
    {
        StatusCode = statusCode;
        ContentType = contentType;
    }

    /// <summary>Gets the HTTP status code returned by the endpoint.</summary>
    public int StatusCode { get; }

    /// <summary>Gets the primary content type produced by the endpoint.</summary>
    public string? ContentType { get; }
}
