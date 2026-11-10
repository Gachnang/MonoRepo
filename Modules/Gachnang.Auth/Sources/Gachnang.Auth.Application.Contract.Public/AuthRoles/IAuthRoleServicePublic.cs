using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Represents public service that manages authentication roles.</summary>
public interface IAuthRoleServicePublic
{
    /// <summary>Gets a paged list of authentication role.</summary>
    /// <param name="request">The request to filter and page the authentication roles.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<Result<PagedResult<AuthRoleDto>, Problem>> GetAuthRolesAsync(
        AuthRoleRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets the maximum <see cref="Gachnang.Core.Entities.IHasConcurrencyToken.ConcurrencyToken" /> for Roles.
    ///     <para>
    ///         The <see cref="Gachnang.Core.Entities.IHasConcurrencyToken.ConcurrencyToken" /> will be the last time (Ticks of UTC
    ///         to not get influenced by timezone) this entity was created or updated so it can be used to detect changes.
    ///     </para>
    /// </summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<Result<long?, Problem>> GetMaxConcurrencyTokenRolesAsync(CancellationToken cancellationToken = default);
}