using Gachnang.Core.Entities;

namespace Gachnang.Auth.AuthRights;

/// <summary>Defines the data transfer object for updating an authentication right.</summary>
public sealed class AuthRightUpdateDto : AuthRightCreateDto, IHasConcurrencyToken
{
    /// <inheritdoc />
    public long ConcurrencyToken { get; set; }
}
