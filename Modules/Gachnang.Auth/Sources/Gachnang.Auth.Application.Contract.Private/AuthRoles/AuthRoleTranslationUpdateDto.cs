using Gachnang.Core.Entities;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Defines a data transfer object for updating a role translation.</summary>
public sealed class AuthRoleTranslationUpdateDto : AuthRoleTranslationCreateDto, IHasConcurrencyToken
{
    /// <inheritdoc />
    public long ConcurrencyToken { get; set; }
}
