using Microsoft.AspNetCore.Identity;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Defines a store for managing roles in the authentication system.</summary>
public interface IAuthRoleStore : IRoleClaimStore<AuthRole>
{
    /// <summary>Finds the roles who have the specified normalized name as an asynchronous operation.</summary>
    /// <param name="normalizedRoleNames">The collection of normalized role name to look for.</param>
    /// <param name="cancellationToken">
    ///     The <see cref="CancellationToken" /> used to propagate notifications that the operation
    ///     should be canceled.
    /// </param>
    Task<IReadOnlyList<AuthRole>> FindByNamesAsync(
        IReadOnlyList<string> normalizedRoleNames,
        CancellationToken cancellationToken = default);

    /// <summary>Gets all roles.</summary>
    /// <param name="cancellationToken">
    ///     The <see cref="CancellationToken" /> used to propagate notifications that the operation
    ///     should be canceled.
    /// </param>
    Task<IReadOnlyList<AuthRole>> GetRolesAsync(CancellationToken cancellationToken = default);
}
