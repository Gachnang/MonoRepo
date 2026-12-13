using Gachnang.Auth.AuthRoles;
using Gachnang.Core.Api;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Refit;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Represents public service that manages authentication users.</summary>
[WithTags(nameof(AuthUsers))]
public interface IAuthUserServicePublic
{
    /// <summary>The route group of the resource, shared by this contract and the private half that inherits it.</summary>
    const string GroupName = ApiConsts.ApiBaseRoute + "/auth/users";

    /// <summary>Gets the current authenticated user.</summary>
    [Get($"{GroupName}/current")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthUserDto>]
    Task<Result<AuthUserDto, Problem>> GetCurrentUserAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets the roles of the current authenticated user: its global roles and, when a tenant is active, its roles
    ///     within it.
    /// </summary>
    [Get($"{GroupName}/current/roles")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<IReadOnlyList<AuthRoleDto>>]
    Task<Result<IReadOnlyList<AuthRoleDto>, Problem>> GetCurrentUserRolesAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Changes the password of the current authenticated user.</summary>
    [Put($"{GroupName}/current/password")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<bool>]
    Task<Result<bool, Problem>> ChangeOwnPasswordAsync(
        [Body(BodySerializationMethod.Serialized)] AuthUserPasswordChangeDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Enables or disables the two factor authentication for the current authenticated user.</summary>
    [Put($"{GroupName}/current/two-factor")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthUserDto>]
    Task<Result<AuthUserDto, Problem>> SetOwnTwoFactorEnabledAsync(
        [Body(BodySerializationMethod.Serialized)] AuthUserTwoFactorToggleDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Verifies a two factor token of the current authenticated user for the given provider.</summary>
    [Post($"{GroupName}/current/two-factor/verification")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<bool>]
    Task<Result<bool, Problem>> VerifyOwnTwoFactorTokenAsync(
        [Body(BodySerializationMethod.Serialized)] AuthUserTwoFactorVerificationDto dto,
        CancellationToken cancellationToken = default);
}
