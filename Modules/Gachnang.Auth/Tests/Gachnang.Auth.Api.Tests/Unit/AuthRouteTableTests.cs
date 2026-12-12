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
        typeof(IAuthRightServicePrivate),
        typeof(IAuthRoleServicePrivate),
        typeof(IAuthRoleRightServicePrivate),
        typeof(IAuthRoleRoleRightServicePrivate),
        typeof(IAuthUserServicePrivate),
        typeof(IAuthTenantServicePrivate),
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
        string[] foreign = RoutesOf(typeof(IAuthRightServicePrivate))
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
                "/auth/role-rights/{authRoleId:Guid}/{authRightId:Guid}",
                StringComparison.Ordinal))
            .ToArray();

        Assert.Contains(assignment, static route => string.Equals(route.Verb, "POST", StringComparison.Ordinal));
        Assert.Contains(assignment, static route => string.Equals(route.Verb, "DELETE", StringComparison.Ordinal));
        Assert.DoesNotContain(assignment, static route => string.Equals(route.Verb, "GET", StringComparison.Ordinal));
        Assert.All(assignment, route => Assert.Equal(nameof(IAuthRoleRightServicePrivate), route.Contract));
    }

    /// <summary>The module segment of the base route is what the gateway routes on, so no route may skip it.</summary>
    [Fact]
    public void Every_route_carries_the_auth_module_segment()
    {
        string[] foreign = AllRoutes()
            .Select(route => route.Template)
            .Where(template => !template.StartsWith("/api/{apiAudience:apiAudience}/auth/", StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        Assert.True(foreign.Length is 0, string.Join(Environment.NewLine, foreign));
    }

    private static IEnumerable<Route> AllRoutes()
    {
        return Contracts.SelectMany(RoutesOf);
    }

    private static IEnumerable<Route> RoutesOf(Type contract)
    {
        // the mapped surface is the contract plus the public half it inherits
        foreach (MethodInfo method in new[]
                     {
                         contract,
                     }
                     .Concat(contract.GetInterfaces())
                     .SelectMany(iface => iface.GetMethods(BindingFlags.Public | BindingFlags.Instance)))
        {
            HttpMethodAttribute? attribute = method.GetCustomAttribute<HttpMethodAttribute>();
            if (attribute is null)
            {
                // the service interface is the contract and may hold methods the module does not expose over http
                continue;
            }

            yield return new(contract.Name, attribute.Method.ToString(), attribute.Path);
        }
    }

    private sealed record Route(string Contract, string Verb, string Template);
}
