using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Gachnang.Auth.AuthRights;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Defines the contract for managing authentication roles, role translations and role inheritance.</summary>
public interface IAuthRoleManager
{
    /// <summary>Gets the roles for the specified (not normalized) role names.</summary>
    Task<IReadOnlyList<AuthRole>> FindByNamesAsync(
        IReadOnlyList<string> roleNames,
        CancellationToken cancellationToken = default);

    /// <summary>Gets all roles.</summary>
    Task<IReadOnlyList<AuthRole>> GetRolesAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the role by id; returns <see cref="NotFoundProblem" /> if not found.</summary>
    Task<Result<AuthRole, Problem>> GetAuthRoleByIdAsync(
        AuthRoleId authRoleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a paged list of roles matching the request.</summary>
    Task<Result<PagedResult<AuthRole>, Problem>> GetAuthRolesPagedAsync(
        AuthRolePrivateRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Checks whether a role with the given (not normalized) name exists, optionally excluding one id.</summary>
    Task<Result<bool, Problem>> ExistsAuthRoleWithNameAsync(
        string roleName,
        AuthRoleId? excludedRoleId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Adds a translation to the store.</summary>
    Task<Result<AuthRoleTranslation, Problem>> AddAuthRoleTranslationAsync(
        AuthRoleTranslation authRoleTranslation,
        CancellationToken cancellationToken = default);

    /// <summary>Updates an existing translation; returns <see cref="NotFoundProblem" /> if not found.</summary>
    Task<Result<AuthRoleTranslation, Problem>> UpdateAuthRoleTranslationAsync(
        AuthRoleTranslation authRoleTranslation,
        CancellationToken cancellationToken = default);

    /// <summary>Removes a translation; returns <see cref="NotFoundProblem" /> if not found.</summary>
    Task<Result<AuthRoleTranslation, Problem>> RemoveAuthRoleTranslationAsync(
        AuthRoleTranslation authRoleTranslation,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the translation by role and translation id; returns <see cref="NotFoundProblem" /> if not found.</summary>
    Task<Result<AuthRoleTranslation, Problem>> GetAuthRoleTranslationByIdAsync(
        AuthRoleId authRoleId,
        AuthRoleTranslationId authRoleTranslationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Adds an inheritance (parent-child) relation between two roles.
    ///     <para>
    ///         The cycle check and the re-computation of the inherited rights run on the state of the current unit of
    ///         work, so an edge that is added there but not committed yet is taken into account.
    ///     </para>
    /// </summary>
    ValueTask<Result<AuthRoleRoleRight, Problem>> AddInheritanceAsync(
        AuthRoleId parentRoleId,
        AuthRoleId childRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Removes an inheritance (parent-child) relation between two roles.
    ///     <para>
    ///         The re-computation of the inherited rights runs on the state of the current unit of work, so call it
    ///         inside the transaction that also commits the removal.
    ///     </para>
    /// </summary>
    ValueTask<Result<AuthRoleRoleRight?, Problem>> RemoveInheritanceAsync(
        AuthRoleId parentRoleId,
        AuthRoleId childRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the inheritance relation of a specific parent and child role.</summary>
    Task<Result<AuthRoleRoleRight?, Problem>> GetInheritanceByParentAndChildAsync(
        AuthRoleId parentRoleId,
        AuthRoleId childRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets all inheritance relations where the specified role is the parent.</summary>
    Task<Result<IReadOnlyList<AuthRoleRoleRight>, Problem>> GetAuthRoleRoleRightByParentAsync(
        AuthRoleId parentRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets all inheritance relations where the specified role is the child.</summary>
    Task<Result<IReadOnlyList<AuthRoleRoleRight>, Problem>> GetAuthRoleRoleRightByChildAsync(
        AuthRoleId childRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets all inheritance relations of the ancestors chain of the specified role (recursive).
    ///     <para>
    ///         Reads the state of the current unit of work: edges that are added or removed there but not committed yet
    ///         are part of the chain.
    ///     </para>
    /// </summary>
    Task<IReadOnlyList<AuthRoleRoleRight>> GetAuthRoleRoleRightsByChildRecursiveAsync(
        AuthRoleId childRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the maximum concurrency token over all roles.</summary>
    Task<Result<long?, Problem>> GetMaxConcurrencyTokenRolesAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the maximum concurrency token over all role-role inheritance relations.</summary>
    Task<Result<long?, Problem>> GetMaxConcurrencyTokenRoleRoleRightsAsync(
        CancellationToken cancellationToken = default);

    // RoleManager<AuthRole> does not have an interface, so we need to define the methods here...

    #region RoleManager<AuthRole>

    /// <summary>The logger used to log messages, warnings and errors.</summary>
    ILogger Logger { get; set; }

    /// <summary>A collection of validators that are called when creating or updating roles.</summary>
    IList<IRoleValidator<AuthRole>> RoleValidators { get; }

    /// <summary>The <see cref="IdentityErrorDescriber" /> used to provider error messages.</summary>
    IdentityErrorDescriber ErrorDescriber { get; set; }

    /// <summary>The <see cref="ILookupNormalizer" /> to use when generating index keys for roles.</summary>
    ILookupNormalizer KeyNormalizer { get; set; }

    /// <summary>Gets the queryable collection of roles.</summary>
    IQueryable<AuthRole> Roles { get; }

    /// <summary>Gets a flag indicating whether this role store supports querying roles.</summary>
    bool SupportsQueryableRoles { get; }

    /// <summary>Gets a flag indicating whether role claims are supported.</summary>
    bool SupportsRoleClaims { get; }

    /// <summary>Creates a new role in the store.</summary>
    Task<IdentityResult> CreateAsync(AuthRole role);

    /// <summary>Updates the normalized role name of the specified role.</summary>
    Task UpdateNormalizedRoleNameAsync(AuthRole role);

    /// <summary>Updates an existing role in the store.</summary>
    Task<IdentityResult> UpdateAsync(AuthRole role);

    /// <summary>Deletes a role from the store.</summary>
    Task<IdentityResult> DeleteAsync(AuthRole role);

    /// <summary>Returns a flag indicating whether the specified role name exists.</summary>
    Task<bool> RoleExistsAsync(string roleName);

    /// <summary>Normalizes the specified key for use as a lookup key.</summary>
    string? NormalizeKey(string? key);

    /// <summary>Finds the role by id.</summary>
    Task<AuthRole?> FindByIdAsync(string roleId);

    /// <summary>Gets the name of the specified role.</summary>
    Task<string?> GetRoleNameAsync(AuthRole role);

    /// <summary>Sets the name of the specified role.</summary>
    Task<IdentityResult> SetRoleNameAsync(AuthRole role, string? name);

    /// <summary>Gets the id of the specified role.</summary>
    Task<string> GetRoleIdAsync(AuthRole role);

    /// <summary>Finds the role by name.</summary>
    Task<AuthRole?> FindByNameAsync(string roleName);

    /// <summary>Adds a claim to a role in the store.</summary>
    Task<IdentityResult> AddClaimAsync(AuthRole role, Claim claim);

    /// <summary>Removes a claim from a role in the store.</summary>
    Task<IdentityResult> RemoveClaimAsync(AuthRole role, Claim claim);

    /// <summary>Gets the claims of the specified role.</summary>
    Task<IList<Claim>> GetClaimsAsync(AuthRole role);

    #endregion
}