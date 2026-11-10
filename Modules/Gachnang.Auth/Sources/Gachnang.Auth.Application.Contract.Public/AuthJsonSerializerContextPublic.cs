using System.Text.Json.Serialization;
using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthTenants;
using Gachnang.Auth.AuthUsers;

namespace Gachnang.Auth;

/// <summary>Defines JsonSerializerContext for Auth module.</summary>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(AuthRoleDto))]
[JsonSerializable(typeof(AuthUserPasswordChangeDto))]
[JsonSerializable(typeof(AuthUserPasswordResetDto))]
[JsonSerializable(typeof(AuthUserTwoFactorToggleDto))]
[JsonSerializable(typeof(AuthUserTwoFactorVerificationDto))]
[JsonSerializable(typeof(AuthUserCreateDto))]
[JsonSerializable(typeof(AuthUserDto))]
[JsonSerializable(typeof(AuthUserUpdateDto))]
[JsonSerializable(typeof(AuthUserWithRolesDto))]
[JsonSerializable(typeof(AuthTenantDto))]
public partial class AuthJsonSerializerContextPublic : JsonSerializerContext;
