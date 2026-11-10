using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Gachnang.Core.Api;

/// <summary>Defines a route constraint for API audiences.</summary>
internal sealed class ApiAudienceConstraint : IRouteConstraint
{
    internal static readonly HashSet<string> Allowed = new(
        Enum.GetNames<ApiAudience>(),
        StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public bool Match(
        HttpContext? httpContext,
        IRouter? route,
        string routeKey,
        RouteValueDictionary values,
        RouteDirection routeDirection)
    {
        return values.TryGetValue(routeKey, out object? value) &&
               value is string valueStr &&
               Allowed.Contains(valueStr);
    }
}