using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Defines a data transfer object for creating a new role translation.</summary>
public class AuthRoleTranslationCreateDto : IAuthRoleTranslation
{
    /// <inheritdoc />
    public string TranslatedName { get; set; } = string.Empty;

    /// <inheritdoc />
    public CultureCode CultureCode { get; set; }
}
