using Gachnang.Core.Entities;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Defines the data transfer object for updating an authentication role.</summary>
public sealed class AuthRoleUpdateDto : AuthRoleCreateDto, IHasConcurrencyToken
{
    /// <inheritdoc />
    public long ConcurrencyToken { get; set; }
}
