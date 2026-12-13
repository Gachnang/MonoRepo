using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Represents a repository for managing roles in the authentication and authorization system.</summary>
public interface IAuthRoleRepository : IHistoryRepository<AuthRole, Guid>,
    IPagedAndFilteredRepository<AuthRole, AuthRolePrivateRequest>,
    IConcurrencyTokenRepository<AuthRole>
{
    /// <summary>Gets an entity by its identifier with current unsaved changes.</summary>
    /// <param name="id">The identifier of the entity.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthRole?> GetByIdWithLocalChangesAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Gets a role by its <see cref="Microsoft.AspNetCore.Identity.IdentityRole{Guid}.NormalizedName" />.</summary>
    /// <remarks>
    ///     This method performs a case-insensitive search for the role name. If no matching role is found, the method
    ///     returns <see langword="null" />.
    /// </remarks>
    /// <param name="normalizedRoleName">
    ///     The normalized name of the role to retrieve.
    ///     <para>Use <see cref="Microsoft.AspNetCore.Identity.ILookupNormalizer" /> to normalize.</para>
    /// </param>
    /// <param name="excludedRoleId">The identification of the role to exclude from the search.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthRole?> GetByRoleNameAsync(
        string normalizedRoleName,
        Guid? excludedRoleId = null,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets a role by its <see cref="Microsoft.AspNetCore.Identity.IdentityRole{Guid}.NormalizedName" /> with current
    ///     unsaved changes.
    /// </summary>
    /// <remarks>
    ///     This method performs a case-insensitive search for the role name. If no matching role is found, the method
    ///     returns <see langword="null" />.
    /// </remarks>
    /// <param name="normalizedRoleName">
    ///     The normalized name of the role to retrieve.
    ///     <para>Use <see cref="Microsoft.AspNetCore.Identity.ILookupNormalizer" /> to normalize.</para>
    /// </param>
    /// <param name="excludedRoleId">The identification of the role to exclude from the search.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthRole?> GetByRoleNameWithLocalChangesAsync(
        string normalizedRoleName,
        Guid? excludedRoleId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Gets roles by their <see cref="Microsoft.AspNetCore.Identity.IdentityRole{Guid}.NormalizedName" />.</summary>
    /// <remarks>
    ///     This method performs a case-insensitive search for the role name. If no matching role is found, the method
    ///     returns <see langword="null" />.
    /// </remarks>
    /// <param name="normalizedRoleNames">
    ///     The normalized name of the role to retrieve.
    ///     <para>Use <see cref="Microsoft.AspNetCore.Identity.ILookupNormalizer" /> to normalize.</para>
    /// </param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRole>> GetByRoleNamesAsync(
        IReadOnlyList<string> normalizedRoleNames,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);
}
