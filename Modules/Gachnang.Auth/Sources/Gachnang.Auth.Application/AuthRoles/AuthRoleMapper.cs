using Gachnang.Core.Extensions;
using Riok.Mapperly.Abstractions;

namespace Gachnang.Auth.AuthRoles;

[Mapper]
internal static partial class AuthRoleMapper
{
    [MapperIgnoreSource(nameof(AuthRole.NormalizedName))]
    [MapperIgnoreSource(nameof(AuthRole.ConcurrencyStamp))]
    [MapProperty(nameof(AuthRole.Translations), nameof(AuthRoleDto.TranslatedName), Use = nameof(MapTranslatedName))]
    public static partial AuthRoleDto ToDto(AuthRole authRole);

    [UserMapping(Default = false)]
    internal static string? MapTranslatedName(List<AuthRoleTranslation> translations)
    {
        return translations.FindTranslation()?.TranslatedName;
    }

    [MapperIgnoreSource(nameof(AuthRole.NormalizedName))]
    [MapperIgnoreSource(nameof(AuthRole.ConcurrencyStamp))]
    [MapProperty(nameof(AuthRole.Translations), nameof(AuthRoleDto.TranslatedName), Use = nameof(MapTranslatedName))]
    [MapProperty(
        nameof(AuthRole.Translations),
        nameof(AuthRoleWithTranslationsDto.Translations),
        Use = nameof(MapTranslation))]
    public static partial AuthRoleWithTranslationsDto ToWithTranslationsDto(AuthRole authRole);

    [UserMapping(Default = false)]
    internal static List<AuthRoleTranslationDto> MapTranslation(List<AuthRoleTranslation> translations)
    {
        return translations.Select(AuthRoleTranslationMapper.ToDto).ToList();
    }

    [MapperIgnoreTarget(nameof(AuthRole.Id))]
    [MapperIgnoreTarget(nameof(AuthRole.ConcurrencyToken))]
    [MapperIgnoreTarget(nameof(AuthRole.CreationTime))]
    [MapperIgnoreTarget(nameof(AuthRole.CreatorId))]
    [MapperIgnoreTarget(nameof(AuthRole.LastModificationTime))]
    [MapperIgnoreTarget(nameof(AuthRole.LastModifierId))]
    [MapperIgnoreTarget(nameof(AuthRole.DeletionTime))]
    [MapperIgnoreTarget(nameof(AuthRole.DeleterId))]
    [MapperIgnoreTarget(nameof(AuthRole.IsDeleted))]
    [MapperIgnoreTarget(nameof(AuthRole.NormalizedName))]
    [MapperIgnoreTarget(nameof(AuthRole.Translations))]
    [MapperIgnoreTarget(nameof(AuthRole.ConcurrencyStamp))]
    public static partial AuthRole ToEntity(AuthRoleCreateDto authRoleCreateDto);

    [MapperIgnoreTarget(nameof(AuthRole.Id))]
    [MapperIgnoreTarget(nameof(AuthRole.CreationTime))]
    [MapperIgnoreTarget(nameof(AuthRole.CreatorId))]
    [MapperIgnoreTarget(nameof(AuthRole.LastModificationTime))]
    [MapperIgnoreTarget(nameof(AuthRole.LastModifierId))]
    [MapperIgnoreTarget(nameof(AuthRole.DeletionTime))]
    [MapperIgnoreTarget(nameof(AuthRole.DeleterId))]
    [MapperIgnoreTarget(nameof(AuthRole.IsDeleted))]
    [MapperIgnoreTarget(nameof(AuthRole.NormalizedName))]
    [MapperIgnoreTarget(nameof(AuthRole.Translations))]
    [MapperIgnoreTarget(nameof(AuthRole.ConcurrencyStamp))]
    public static partial void ApplyOnEntity(AuthRoleUpdateDto authRoleUpdateDto, AuthRole authRole);
}
