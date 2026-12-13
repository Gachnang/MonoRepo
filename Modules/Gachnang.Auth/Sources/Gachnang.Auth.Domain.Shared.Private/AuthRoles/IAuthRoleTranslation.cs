using Gachnang.Core.Localization;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Represents a translation for the <see cref="IAuthRole" />.</summary>
public interface IAuthRoleTranslation : IObjectTranslation
{
    /// <summary>Gets or sets the translated name for this role.</summary>
    string TranslatedName { get; set; }
}
