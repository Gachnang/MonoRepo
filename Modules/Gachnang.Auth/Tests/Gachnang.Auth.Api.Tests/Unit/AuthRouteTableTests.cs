using System.Reflection;
using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthTenants;
using Gachnang.Auth.AuthUsers;
using Refit;

namespace Gachnang.Auth.Unit;

/// <summary>Guards the endpoint surface: one owner per route, no state-changing GET.</summary>
public sealed class AuthRouteTableTests
{
    private static readonly Type[] Contracts =
    [
        typeof(IAuthRightServiceApi),
        typeof(IAuthRoleServiceApi),
        typeof(IAuthRoleRightServiceApi),
        typeof(IAuthRoleRoleRightServiceApi),
        typeof(IAuthUserServiceApi),
        typeof(IAuthTenantServiceApi)
    ];

    /// <summary>Every route template is declared by exactly one contract, so it is registered exactly once.</summary>
    [Fact]
    public void Every_route_is_declared_by_exactly_one_contract()
    {
        string[] duplicates = AllRoutes()
            .GroupBy(route => (route.Verb, route.Template))
            .Where(group => group.Count() > 1)
            .Select(group => $"{group.Key.Verb} {group.Key.Template} declared by " +
                             string.Join(" and ", group.Select(route => route.Contract)))
            .ToArray();

        Assert.True(duplicates.Length is 0, string.Join(Environment.NewLine, duplicates));
    }

    /// <summary>The rights contract owns the rights routes only; it must not reach into other features' groups.</summary>
    [Fact]
    public void Rights_contract_declares_only_rights_routes()
    {
        string[] foreign = RoutesOf(typeof(IAuthRightServiceApi))
            .Where(route => !route.Template.Contains("/rights", StringComparison.Ordinal))
            .Select(route => $"{route.Verb} {route.Template}")
            .ToArray();

        Assert.True(foreign.Length is 0, string.Join(Environment.NewLine, foreign));
    }

    /// <summary>Assigning and removing a right on a role change state, so they are only reachable via POST and DELETE.</summary>
    [Fact]
    public void Role_right_assignment_is_never_reachable_by_get()
    {
        Route[] assignment = AllRoutes()
            .Where(route => route.Template.EndsWith(
                "/v1/role-rights/{authRoleId:Guid}/{authRightId:Guid}",
                StringComparison.Ordinal))
            .ToArray();

        Assert.Contains(assignment, static route => string.Equals(route.Verb, "POST", StringComparison.Ordinal));
        Assert.Contains(assignment, static route => string.Equals(route.Verb, "DELETE", StringComparison.Ordinal));
        Assert.DoesNotContain(assignment, static route => string.Equals(route.Verb, "GET", StringComparison.Ordinal));
        Assert.All(assignment, route => Assert.Equal(nameof(IAuthRoleRightServiceApi), route.Contract));
    }

    private static IEnumerable<Route> AllRoutes() => Contracts.SelectMany(RoutesOf);

    private static IEnumerable<Route> RoutesOf(Type contract)
    {
        foreach (MethodInfo method in contract.GetMethods(BindingFlags.Public | BindingFlags.Instance))
        {
            HttpMethodAttribute? attribute = method.GetCustomAttribute<HttpMethodAttribute>();
            if (attribute is null)
            {
                throw new InvalidOperationException($"{contract.Name}.{method.Name} has no http method attribute");
            }

            yield return new Route(contract.Name, attribute.Method.ToString(), attribute.Path);
        }
    }

    private sealed record Route(string Contract, string Verb, string Template);
}