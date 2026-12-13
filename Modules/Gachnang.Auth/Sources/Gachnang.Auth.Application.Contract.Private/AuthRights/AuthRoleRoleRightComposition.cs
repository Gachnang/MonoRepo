using System.Diagnostics.CodeAnalysis;
using Gachnang.Auth.AuthRoles;
using Gachnang.Core.Entities;

namespace Gachnang.Auth.AuthRights;

/// <summary>Defines the composition of inheritance between two roles to inherit rights.</summary>
[SuppressMessage(
    "ReSharper",
    "UnusedAutoPropertyAccessor.Global",
    Justification
        = "Response DTO referenced from AuthRoleRightComposition.AuthRoleRoleRights and serialized by System.Text.Json from the rights endpoints: the serializer reads the properties by reflection; AuthRightManager populates them (GetAuthRoleRoleRightCompositionByChildAsync).")]
public sealed class AuthRoleRoleRightComposition : IAuthRoleRoleRight<AuthRoleId>, IHasHistory<AuthRoleRoleRightId>
{
    /// <summary>Gets the list of rights that are directly assigned to the role.</summary>
    public IReadOnlyList<AuthRoleRightDto> AuthRoleRights { get; set; } = [];

    /// <summary>
    ///     Gets the list of roles from which the role <see cref="AuthRoleRoleRightDto.ParentRoleId" /> inherits rights.
    ///     <para>
    ///         This <see cref="AuthRoleRoleRightDto.ParentRoleId" /> is equal to
    ///         <see cref="AuthRoleRoleRightDto.ChildRoleId" />.
    ///     </para>
    /// </summary>
    public IReadOnlyList<AuthRoleRoleRightComposition> AuthRoleRoleRights { get; set; } = [];

    /// <inheritdoc />
    public AuthRoleId ParentRoleId { get; set; }

    /// <inheritdoc />
    public AuthRoleId ChildRoleId { get; set; }

    /// <inheritdoc />
    public AuthRoleRoleRightId Id { get; set; }
}
