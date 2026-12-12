using System.Diagnostics.CodeAnalysis;

namespace Gachnang.Core.Api;

/// <summary>
///     Specifies that the endpoint is for a specific audience.
///     <para>
///         Adds a call to <c>Gachnang.Core.Extensions.EndpointRouteBuilderExtensions.HasApiAudience{TBuilder}</c> on the
///         endpoint.
///     </para>
/// </summary>
[AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = true)]
[SuppressMessage(
    "ReSharper",
    "UnusedAutoPropertyAccessor.Global",
    Justification
        = "The EndpointGenerator source generator reads the audiences through AttributeData constructor arguments (AbstractsAttributes.GetApiAudiencesAttribute); the property exposes the constructor value in the standard attribute pattern and is never invoked from code.")]
public sealed class MapApiAudienceAttribute : Attribute
{
    /// <summary>Initializes a new instance of the <see cref="MapApiAudienceAttribute" /> class.</summary>
    /// <param name="audience">The list of audiences for the endpoint.</param>
    public MapApiAudienceAttribute(params ApiAudience[] audience)
    {
        Audience = audience;
    }

    /// <summary>The list of audiences for the endpoint.</summary>
    public ApiAudience[] Audience { get; }
}
