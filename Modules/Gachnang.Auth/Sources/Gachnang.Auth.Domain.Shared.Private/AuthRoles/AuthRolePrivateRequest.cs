namespace Gachnang.Auth.AuthRoles;

/// <summary>Defines a filtered pagination request for roles.</summary>
public sealed class AuthRolePrivateRequest : AuthRoleRequest
{
    /// <summary>Initializes a new instance of the <see cref="AuthRolePrivateRequest" /> class.</summary>
    public AuthRolePrivateRequest() { }

    /// <summary>
    ///     Initializes a new instance of the <see cref="AuthRolePrivateRequest" /> class using the specified
    ///     <see cref="AuthRoleRequest" /> values, setting <see cref="IsPublic" /> to <see langword="true" />.
    /// </summary>
    public AuthRolePrivateRequest(AuthRoleRequest request)
    {
        IsPublic = true;

        Name = request.Name;
        Skip = request.Skip;
        Take = request.Take;
        SortOrder = request.SortOrder;
    }

    /// <summary>
    ///     The <see cref="IAuthRole.IsPublic" /> should be this value when not <see langword="null" />.
    ///     <para>
    ///         Based on the requesters rights it is possible, that this value can not be set to <see langword="false" /> or
    ///         <see langword="null" /> and the service will return a <see cref="Gachnang.Core.Problems.ForbiddenProblem" />.
    ///     </para>
    /// </summary>
    public bool? IsPublic { get; set; }
}
