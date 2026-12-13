using Gachnang.Core.Localization;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Defines the data transfer object for an authentication role with translations.</summary>
public sealed class AuthRoleWithTranslationsDto : AuthRoleDto, IMultiLingualObject<AuthRoleTranslationDto>
{
    /// <inheritdoc />
    public List<AuthRoleTranslationDto> Translations { get; set; } = [];
}
