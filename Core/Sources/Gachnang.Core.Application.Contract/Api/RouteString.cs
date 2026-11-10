using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace Gachnang.Core.Api;

/// <summary>Represents a route template.</summary>
[DebuggerDisplay("{Pattern}")]
public readonly struct RouteString
{
    /// <summary>Initializes a new instance of the <see cref="RouteString" /> struct.</summary>
    /// <param name="basePath">The route template string</param>
    /// <param name="pattern">The route pattern string.</param>
    /// <param name="isPublic">Indicates whether the route is public.</param>
    public RouteString(
        [StringSyntax("Route")] string basePath,
        [StringSyntax("Route")] string pattern,
        bool isPublic = false)
    {
        BasePath = basePath;
        Pattern = pattern;
        IsPublic = isPublic;
    }

    /// <summary>Implicitly converts a <see cref="RouteString" /> to a string.</summary>
    public static implicit operator string(RouteString routeString)
    {
        return routeString.ToString();
    }

    /// <summary>The route template string.</summary>
    [StringSyntax("Route")]
    public string Pattern { get; }

    /// <summary>The base path of the route.</summary>
    [StringSyntax("Route")]
    public string BasePath { get; }

    /// <summary>Indicates whether the route is public.</summary>
    public bool IsPublic { get; }

    /// <summary>Returns the route template string.</summary>
    /// <returns>The route template string.</returns>
    public override string ToString()
    {
        if (string.IsNullOrEmpty(BasePath))
        {
            return Pattern;
        }

        if (string.IsNullOrEmpty(Pattern))
        {
            return BasePath;
        }

        return BasePath.EndsWith('/') || Pattern.StartsWith('/') ? $"{BasePath}{Pattern}" : $"{BasePath}/{Pattern}";
    }
}