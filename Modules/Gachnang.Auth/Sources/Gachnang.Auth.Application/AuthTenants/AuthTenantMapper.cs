namespace Gachnang.Auth.AuthTenants;

/// <summary>Maps between <see cref="AuthTenant" /> domain entities and DTOs.</summary>
internal static class AuthTenantMapper
{
    public static AuthTenant ToEntity(AuthTenantCreateDto dto)
    {
        return new() { TenantName = dto.TenantName };
    }

    public static void ApplyOnEntity(AuthTenantUpdateDto dto, AuthTenant tenant)
    {
        tenant.TenantName = dto.TenantName;
    }

    public static AuthTenantDto ToDto(AuthTenant tenant)
    {
        return new()
        {
            Id = tenant.Id,
            TenantName = tenant.TenantName,
            ConcurrencyToken = tenant.ConcurrencyToken,
            CreationTime = tenant.CreationTime,
            CreatorId = tenant.CreatorId,
            IsDeleted = tenant.IsDeleted,
            DeletionTime = tenant.DeletionTime,
            DeleterId = tenant.DeleterId,
            LastModificationTime = tenant.LastModificationTime,
            LastModifierId = tenant.LastModifierId,
        };
    }
}
