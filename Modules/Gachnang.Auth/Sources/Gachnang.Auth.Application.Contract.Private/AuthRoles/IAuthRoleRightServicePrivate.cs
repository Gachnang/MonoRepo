using Gachnang.Auth.AuthRights;
using Gachnang.Core.Api;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Refit;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Represents private service that manages the assignment of rights to roles.</summary>
[WithTags(nameof(AuthRights))]
public interface IAuthRoleRightServicePrivate
{
    private const string RoleRightsGroup = ApiConsts.ApiBaseRoute + "/auth/role-rights";
    private const string RightsGroup = ApiConsts.ApiBaseRoute + "/auth/rights";

    /// <summary>Adds a right to a role.</summary>
    /// <param name="authRoleId">The identifier of the role to which the right will be added.</param>
    /// <param name="authRightId">The identifier of the right to be added to the role.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Post($"{RoleRightsGroup}/{{authRoleId:Guid}}/{{authRightId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthRoleRightDto>]
    Task<Result<AuthRoleRightDto, Problem>> AddAuthRightToAuthRoleAsync(
        AuthRoleId authRoleId,
        AuthRightId authRightId,
        CancellationToken cancellationToken = default);

    /// <summary>Removes a right from a role.</summary>
    /// <param name="authRoleId">The identifier of the role from which the right will be removed.</param>
    /// <param name="authRightId">The identifier of the right to be removed from the role.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Delete($"{RoleRightsGroup}/{{authRoleId:Guid}}/{{authRightId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthRoleRightDto>]
    Task<Result<AuthRoleRightDto, Problem>> RemoveAuthRightFromAuthRoleAsync(
        AuthRoleId authRoleId,
        AuthRightId authRightId,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets the authentication rights directly assigned to the single role with the specified
    ///     <paramref name="authRoleId" />.
    /// </summary>
    /// <param name="authRoleId">The identifier of the role to be retrieved its associated rights.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{RightsGroup}/by-role-id/{{authRoleId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<IReadOnlyList<AuthRoleRightDto>>]
    Task<Result<IReadOnlyList<AuthRoleRightDto>, Problem>> GetAuthRightsByRoleIdAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets the mappings of authentication rights by the roles with the specified <paramref name="authRoleNames" />,
    ///     one entry per requested name.
    /// </summary>
    /// <param name="authRoleNames">
    ///     The normalized names of the roles to be retrieved their associated rights, sent as repeated
    ///     <c>authRoleNames</c> query keys. An array and not a list: a minimal api builds a repeated query key only into an
    ///     array, <c>List</c>, <c>IList</c> and <c>IReadOnlyList</c> throw while the endpoint is built and <c>IEnumerable</c>
    ///     arrives empty without an error.
    /// </param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{RightsGroup}/by-role-names")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<IReadOnlyDictionary<string, IReadOnlyList<AuthRightDto>>>]
    Task<Result<IReadOnlyDictionary<string, IReadOnlyList<AuthRightDto>>, Problem>>
        GetAuthRightMappingsByRoleNamesAsync(
            [Query] string[] authRoleNames,
            CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets the mappings of authentication rights by a single role with the specified
    ///     <paramref name="authRoleName" />.
    /// </summary>
    /// <param name="authRoleName">The normalized name of the role to be retrieved its associated rights.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{RightsGroup}/by-role-name/{{authRoleName}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<IReadOnlyList<AuthRightDto>>]
    Task<Result<IReadOnlyList<AuthRightDto>, Problem>> GetAuthRightMappingsByRoleNameAsync(
        string authRoleName,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the rights associated with the specified <paramref name="authRoleId" /> as composition.</summary>
    /// <param name="authRoleId">The identifier of the role whose rights should be retrieved.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    [Get($"{RoleRightsGroup}/{{authRoleId:Guid}}/composition")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthRoleRightComposition>]
    Task<Result<AuthRoleRightComposition, Problem>> GetAuthRightCompositionsByRoleIdAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the maximum concurrency token for role right mappings.</summary>
    [Get($"{RoleRightsGroup}/max-concurrency-token-mapping")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<long>]
    Task<Result<long?, Problem>> GetMaxConcurrencyTokenRoleRightMappingAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Gets the maximum concurrency token for role rights.</summary>
    [Get($"{RoleRightsGroup}/max-concurrency-token")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<long>]
    Task<Result<long?, Problem>> GetMaxConcurrencyTokenRoleRightsAsync(CancellationToken cancellationToken = default);
}
