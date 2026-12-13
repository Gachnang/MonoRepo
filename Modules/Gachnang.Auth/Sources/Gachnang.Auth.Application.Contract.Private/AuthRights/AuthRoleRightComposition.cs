using System.Diagnostics.CodeAnalysis;
using Gachnang.Auth.AuthRoles;

namespace Gachnang.Auth.AuthRights;

/// <summary>Defines the full composition of rights for a role.</summary>
[SuppressMessage(
    "ReSharper",
    "UnusedAutoPropertyAccessor.Global",
    Justification
        = "Response DTO serialized by System.Text.Json from the rights endpoints ([ProducesResponse<AuthRoleRightComposition>] on IAuthRoleRightServicePrivate): the serializer reads the properties by reflection; AuthRightManager populates them through object initializers.")]
public sealed class AuthRoleRightComposition
{
    /// <summary>Gets the identifier for this role.</summary>
    public AuthRoleId AuthRoleId { get; set; }

    /// <summary>Gets the list of rights that are directly assigned to the role <see cref="AuthRoleId" />.
    ///     <para>This <see cref="AuthRoleId" /> is equal to <see cref="AuthRoleRightDto.AuthRoleId" />.</para>
    /// </summary>
    public IReadOnlyList<AuthRoleRightDto> AuthRoleRights { get; set; } = new List<AuthRoleRightDto>();

    /// <summary>Gets the list of roles from which the role <see cref="AuthRoleId" /> inherits rights.
    ///     <para>This <see cref="AuthRoleId" /> is equal to <see cref="AuthRoleRoleRightDto.ChildRoleId" /></para>
    /// </summary>
    public IReadOnlyList<AuthRoleRoleRightComposition> AuthRoleRoleRights { get; set; }
        = new List<AuthRoleRoleRightComposition>();
}
