using Riok.Mapperly.Abstractions;

namespace Gachnang.Auth.AuthRights;

[Mapper]
internal static partial class AuthRoleRightMapper
{
    public static partial AuthRoleRightDto ToDto(AuthRoleRight authRight);
}
