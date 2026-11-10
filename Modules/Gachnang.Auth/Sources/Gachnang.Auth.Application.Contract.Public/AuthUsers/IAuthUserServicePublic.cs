using Gachnang.Auth.AuthRoles;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Represents public service that manages authentication users.</summary>
public interface IAuthUserServicePublic
{
    /// <summary>Gets the current authenticated user.</summary>
    Task<Result<AuthUserDto, Problem>> GetCurrentUserAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets the roles of the current authenticated user: its global roles and, when a tenant is active, its roles
    ///     within it.
    /// </summary>
    Task<Result<IReadOnlyList<AuthRoleDto>, Problem>> GetCurrentUserRolesAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Changes the password of the current authenticated user.</summary>
    Task<Result<bool, Problem>> ChangeOwnPasswordAsync(
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default);


    /// <summary>Enables or disables the two factor authentication for the current authenticated user.</summary>
    Task<Result<AuthUserDto, Problem>> SetOwnTwoFactorEnabledAsync(
        AuthUserTwoFactorToggleDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Verifies a two factor token of the current authenticated user for the given provider.</summary>
    Task<Result<bool, Problem>> VerifyOwnTwoFactorTokenAsync(
        string provider,
        string token,
        CancellationToken cancellationToken = default);
}
