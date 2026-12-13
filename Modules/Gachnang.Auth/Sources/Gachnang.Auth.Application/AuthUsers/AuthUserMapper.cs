using Gachnang.Auth.AuthRoles;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Maps between <see cref="AuthUser" /> domain entities and DTOs.</summary>
internal static class AuthUserMapper
{
    public static AuthUser ToEntity(AuthUserCreateDto dto)
    {
        return new()
        {
            UserName = dto.UserName,
            Email = dto.Email,
            EmailConfirmed = dto.EmailConfirmed,
            PhoneNumber = dto.PhoneNumber,
            PhoneNumberConfirmed = dto.PhoneNumberConfirmed,
            LockoutEnd = dto.LockoutEnd,
            LockoutEnabled = dto.LockoutEnabled,
        };
    }

    public static void ApplyOnEntity(AuthUserUpdateDto dto, AuthUser user)
    {
        user.UserName = dto.UserName;
        user.PhoneNumber = dto.PhoneNumber;
        user.PhoneNumberConfirmed = dto.PhoneNumberConfirmed;
        user.LockoutEnd = dto.LockoutEnd;
        user.LockoutEnabled = dto.LockoutEnabled;
    }

    public static AuthUserDto ToDto(AuthUser user)
    {
        return new()
        {
            Id = new(user.Id),
            UserName = user.UserName,
            Email = user.Email,
            EmailConfirmed = user.EmailConfirmed,
            PhoneNumber = user.PhoneNumber,
            PhoneNumberConfirmed = user.PhoneNumberConfirmed,
            LockoutEnd = user.LockoutEnd,
            LockoutEnabled = user.LockoutEnabled,
            ConcurrencyToken = user.ConcurrencyToken,
            CreationTime = user.CreationTime,
            CreatorId = user.CreatorId,
            IsDeleted = user.IsDeleted,
            DeletionTime = user.DeletionTime,
            DeleterId = user.DeleterId,
            LastModificationTime = user.LastModificationTime,
            LastModifierId = user.LastModifierId,
        };
    }

    public static AuthUserWithRolesDto ToWithRolesDto(AuthUser user, IReadOnlyList<AuthRole> roles)
    {
        return new()
        {
            Id = new(user.Id),
            UserName = user.UserName,
            Email = user.Email,
            EmailConfirmed = user.EmailConfirmed,
            PhoneNumber = user.PhoneNumber,
            PhoneNumberConfirmed = user.PhoneNumberConfirmed,
            LockoutEnd = user.LockoutEnd,
            LockoutEnabled = user.LockoutEnabled,
            ConcurrencyToken = user.ConcurrencyToken,
            CreationTime = user.CreationTime,
            CreatorId = user.CreatorId,
            IsDeleted = user.IsDeleted,
            DeletionTime = user.DeletionTime,
            DeleterId = user.DeleterId,
            LastModificationTime = user.LastModificationTime,
            LastModifierId = user.LastModifierId,
            RoleIds = roles.Select(r => new AuthRoleId(r.Id)).ToList(),
        };
    }
}
