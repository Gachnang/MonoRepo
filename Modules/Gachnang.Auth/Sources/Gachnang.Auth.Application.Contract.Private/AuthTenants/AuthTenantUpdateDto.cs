using Gachnang.Core.Entities;

namespace Gachnang.Auth.AuthTenants;

/// <summary>Represents the data transfer object used to update an existing tenant.</summary>
public sealed class AuthTenantUpdateDto : AuthTenantCreateDto, IHasConcurrencyToken
{
    /// <inheritdoc />
    public long ConcurrencyToken { get; set; }
}
