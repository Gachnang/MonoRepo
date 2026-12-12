using System.Text.Json.Serialization;
using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthTenants;
using Gachnang.Auth.AuthUsers;

namespace Gachnang.Auth;

/// <summary>Defines JsonSerializerContext for Auth module.</summary>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(AuthRightCreateDto))]
[JsonSerializable(typeof(AuthRightDto))]
[JsonSerializable(typeof(AuthRightUpdateDto))]
[JsonSerializable(typeof(AuthRoleRightDto))]
[JsonSerializable(typeof(AuthRoleRoleRightDto))]
[JsonSerializable(typeof(AuthRoleCreateDto))]
[JsonSerializable(typeof(AuthRoleTranslationCreateDto))]
[JsonSerializable(typeof(AuthRoleTranslationDto))]
[JsonSerializable(typeof(AuthRoleTranslationUpdateDto))]
[JsonSerializable(typeof(AuthRoleUpdateDto))]
[JsonSerializable(typeof(AuthRoleWithTranslationsDto))]
[JsonSerializable(typeof(AuthTenantCreateDto))]
[JsonSerializable(typeof(AuthTenantUpdateDto))]
[JsonSerializable(typeof(ClaimDto))]
public partial class AuthJsonSerializerContextPrivate : JsonSerializerContext;
