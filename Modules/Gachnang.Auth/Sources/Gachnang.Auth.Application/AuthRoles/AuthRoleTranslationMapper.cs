using Riok.Mapperly.Abstractions;

namespace Gachnang.Auth.AuthRoles;

[Mapper]
internal static partial class AuthRoleTranslationMapper
{
    public static partial AuthRoleTranslationDto ToDto(AuthRoleTranslation authRoleTranslation);

    [MapperIgnoreTarget(nameof(AuthRoleTranslation.Id))]
    [MapperIgnoreTarget(nameof(AuthRoleTranslation.ConcurrencyToken))]
    [MapperIgnoreTarget(nameof(AuthRoleTranslation.CreationTime))]
    [MapperIgnoreTarget(nameof(AuthRoleTranslation.CreatorId))]
    [MapperIgnoreTarget(nameof(AuthRoleTranslation.LastModificationTime))]
    [MapperIgnoreTarget(nameof(AuthRoleTranslation.LastModifierId))]
    [MapperIgnoreTarget(nameof(AuthRoleTranslation.DeletionTime))]
    [MapperIgnoreTarget(nameof(AuthRoleTranslation.DeleterId))]
    [MapperIgnoreTarget(nameof(AuthRoleTranslation.IsDeleted))]
    [MapperIgnoreTarget(nameof(AuthRoleTranslation.AuthRoleId))]
    public static partial AuthRoleTranslation ToEntity(AuthRoleTranslationCreateDto authRoleTranslationCreateDto);

    [MapperIgnoreTarget(nameof(AuthRoleTranslation.Id))]
    [MapperIgnoreTarget(nameof(AuthRoleTranslation.CreationTime))]
    [MapperIgnoreTarget(nameof(AuthRoleTranslation.CreatorId))]
    [MapperIgnoreTarget(nameof(AuthRoleTranslation.LastModificationTime))]
    [MapperIgnoreTarget(nameof(AuthRoleTranslation.LastModifierId))]
    [MapperIgnoreTarget(nameof(AuthRoleTranslation.DeletionTime))]
    [MapperIgnoreTarget(nameof(AuthRoleTranslation.DeleterId))]
    [MapperIgnoreTarget(nameof(AuthRoleTranslation.IsDeleted))]
    [MapperIgnoreTarget(nameof(AuthRoleTranslation.AuthRoleId))]
    public static partial void ApplyOnEntity(
        AuthRoleTranslationUpdateDto authRoleTranslationUpdateDto,
        AuthRoleTranslation authRoleTranslation);
}
