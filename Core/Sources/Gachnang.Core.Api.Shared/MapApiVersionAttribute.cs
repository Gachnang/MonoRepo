namespace Gachnang.Core.Api;

/// <summary>
///     Specifies that the endpoint supports the specified API version.
///     <para>
///         Adds a call to
///         <c>Microsoft.AspNetCore.Builder.IEndpointConventionBuilderExtensions.HasApiVersion{TBuilder}(TBuilder, int, int?, string)</c>
///         on the endpoint.
///     </para>
/// </summary>
[AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = true)]
public sealed class MapApiVersionAttribute : Attribute
{
    /// <summary>Initializes a new instance of the <see cref="MapApiVersionAttribute" /> class.</summary>
    /// <param name="majorVersion">The major version number.</param>
    /// <param name="minorVersion">The optional minor version number.</param>
    /// <param name="status">The optional version status.</param>
    public MapApiVersionAttribute(int majorVersion = 1, int minorVersion = -1, string? status = null)
    {
        MajorVersion = majorVersion;
        MinorVersion = minorVersion;
        Status = status;
    }

    /// <summary>The major version number.</summary>
    public int MajorVersion { get; }

    /// <summary>Gets the minor version number.</summary>
    public int? MinorVersion { get; }

    /// <summary>The version status.</summary>
    /// <remarks>
    ///     The version status typically allows services to indicate pre-release or test versions that are not release
    ///     quality or guaranteed to be supported. Example values might include "Alpha", "Beta", "RC", etc.
    /// </remarks>
    public string? Status { get; }
}