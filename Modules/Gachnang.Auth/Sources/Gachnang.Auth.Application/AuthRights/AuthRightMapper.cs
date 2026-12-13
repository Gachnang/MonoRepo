using Riok.Mapperly.Abstractions;

namespace Gachnang.Auth.AuthRights;

[Mapper]
internal static partial class AuthRightMapper
{
    [MapperIgnoreSource(nameof(AuthRight.NormalizedRightName))]
    public static partial AuthRightDto ToDto(AuthRight authRight);

    [MapperIgnoreTarget(nameof(AuthRight.Id))]
    [MapperIgnoreTarget(nameof(AuthRight.ConcurrencyToken))]
    [MapperIgnoreTarget(nameof(AuthRight.CreationTime))]
    [MapperIgnoreTarget(nameof(AuthRight.CreatorId))]
    [MapperIgnoreTarget(nameof(AuthRight.LastModificationTime))]
    [MapperIgnoreTarget(nameof(AuthRight.LastModifierId))]
    [MapperIgnoreTarget(nameof(AuthRight.DeletionTime))]
    [MapperIgnoreTarget(nameof(AuthRight.DeleterId))]
    [MapperIgnoreTarget(nameof(AuthRight.IsDeleted))]
    [MapperIgnoreTarget(nameof(AuthRight.NormalizedRightName))]
    public static partial AuthRight ToEntity(AuthRightCreateDto authRightCreateDto);

    [MapperIgnoreTarget(nameof(AuthRight.Id))]
    [MapperIgnoreTarget(nameof(AuthRight.CreationTime))]
    [MapperIgnoreTarget(nameof(AuthRight.CreatorId))]
    [MapperIgnoreTarget(nameof(AuthRight.LastModificationTime))]
    [MapperIgnoreTarget(nameof(AuthRight.LastModifierId))]
    [MapperIgnoreTarget(nameof(AuthRight.DeletionTime))]
    [MapperIgnoreTarget(nameof(AuthRight.DeleterId))]
    [MapperIgnoreTarget(nameof(AuthRight.IsDeleted))]
    [MapperIgnoreTarget(nameof(AuthRight.NormalizedRightName))]
    public static partial void ApplyOnEntity(AuthRightUpdateDto authRightUpdateDto, AuthRight authRight);
}
