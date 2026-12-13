using Gachnang.Core.Api;

namespace Gachnang.Gateway.Routing;

/// <summary>
///     Provides the coverage check of a documented path against the configured route patterns of a cluster. Both
///     sides are templates: a parameter answers any segment, a catch-all answers the rest of the path.
/// </summary>
internal static class RouteCoverage
{
    /// <summary>
    ///     <see langword="true" /> when one of <paramref name="patterns" /> routes the request the documented
    ///     <paramref name="path" /> describes: every segment of the pattern is a wildcard or the same literal as the segment
    ///     of the path, and the pattern ends with a catch-all or ends where the path ends.
    /// </summary>
    /// <param name="patterns">The route patterns of a cluster, as the configuration names them.</param>
    /// <param name="path">The path a document of that cluster documents.</param>
    public static bool IsCovered(IReadOnlyList<string> patterns, string path)
    {
        string[] segments = Split(path);
        return patterns.Any(pattern => Covers(Split(pattern), segments));
    }

    /// <summary>
    ///     The pattern that would cover <paramref name="path" /> and the paths of its group: the literal prefix of the
    ///     path with a catch-all behind it. The audience segment comes back as <see cref="ApiConsts.ApiAudienceParameter" />:
    ///     the configuration holds one list read by every gateway instance, so the concrete audience of this instance is not
    ///     the pattern to write down.
    /// </summary>
    public static string GetSuggestedPattern(string path)
    {
        string[] segments = Split(path);
        int firstWildcard = Array.FindIndex(segments, static segment => IsWildcard(segment));
        int prefix = firstWildcard < 0 ? segments.Length : firstWildcard;
        if (prefix == 0)
        {
            return "/{**catch-all}";
        }

        if (prefix > 1 && Enum.TryParse<ApiAudience>(segments[1], true, out _))
        {
            segments[1] = ApiConsts.ApiAudienceParameter;
        }

        return $"/{string.Join('/', segments[..prefix])}/{{**catch-all}}";
    }

    private static bool Covers(string[] pattern, string[] path)
    {
        for (int i = 0; i < pattern.Length; i++)
        {
            // a catch-all answers this segment and every one behind it, none included
            if (pattern[i].StartsWith("{**", StringComparison.Ordinal))
            {
                return true;
            }

            if (i >= path.Length)
            {
                return false;
            }

            if (IsWildcard(pattern[i]) || IsWildcard(path[i]))
            {
                continue;
            }

            if (!string.Equals(pattern[i], path[i], StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        // without a catch-all the pattern ends where the path ends: /api/public/auth/users answers that path alone, not the
        // paths behind it
        return pattern.Length == path.Length;
    }

    private static bool IsWildcard(string segment)
    {
        return segment.StartsWith('{');
    }

    private static string[] Split(string path)
    {
        return path.Split('/', StringSplitOptions.RemoveEmptyEntries);
    }
}
