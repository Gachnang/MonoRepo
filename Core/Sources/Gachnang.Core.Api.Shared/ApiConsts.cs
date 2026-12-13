using System.Text.RegularExpressions;

namespace Gachnang.Core.Api;

/// <summary>Helpers for generating route versions.</summary>
public static class ApiConsts
{
    /// <summary>The prefix for base route for API.</summary>
    public const string ApiBaseRoutePrefix = "api";

    /// <summary>Parameter type for API audience in route.</summary>
    public const string ApiAudienceConstraint = "apiAudience";

    /// <summary>Parameter for API audience in route.</summary>
    public const string ApiAudienceParameter = $"{{apiAudience:{ApiAudienceConstraint}}}";

    /// <summary>
    ///     The base route of every API module. The audience selects the document, the module names its own segment behind
    ///     it and a version segment stays optional: a route without one is version 1.
    /// </summary>
    public const string ApiBaseRoute = $"/{ApiBaseRoutePrefix}/{ApiAudienceParameter}";

    /// <summary>The prefix for API version in route.</summary>
    public const string ApiVersionPrefix = "v";

    /// <summary>The Version part of the route for version 1.</summary>
    public const string ApiVersion1 = $"{ApiVersionPrefix}1";

    /// <summary>
    ///     A regular expression to match API version strings in routes, capturing the version number and any optional
    ///     suffix.
    /// </summary>
    public static readonly Regex ApiVersionRegex = new(
        @$"(?:^|\/)(?<version>({ApiVersionPrefix}(?<apiVersion>(?<major>\d+)(?:\.(?<minor>\d+))?(?:-(?<status>\w+))?)))(?:$|\/)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture,
        TimeSpan.FromSeconds(10));
}
