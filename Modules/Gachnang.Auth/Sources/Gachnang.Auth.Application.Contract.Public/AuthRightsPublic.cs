namespace Gachnang.Auth;

/// <summary>Contains constants for rights used in public part of the <see cref="Gachnang.Auth" /> module.</summary>
public static class AuthRightsPublic
{
    /// <summary>Represents the prefix used for rights of this module.</summary>
    private const string RightPrefix = $"{nameof(Gachnang)}.{nameof(Auth)}.Public.";

    /// <summary>Gets all rights constants defined in this class and its nested classes.</summary>
    public static IEnumerable<string> AllRights()
    {
        yield return AuthRoles.Read;
    }

    /// <summary>Rights for <see cref="Gachnang.Auth.AuthRoles.AuthRoleDto" />.</summary>
    public static class AuthRoles
    {
        /// <summary>
        ///     Right to read <see cref="Gachnang.Auth.AuthRoles.AuthRoleDto" />.
        ///     <para>
        ///         Only allows to read public roles where <see cref="Gachnang.Auth.AuthRoles.AuthRoleDto.IsPublic" /> is
        ///         <see langword="true" />.
        ///     </para>
        /// </summary>
        public const string Read = $"{RightPrefix}{nameof(AuthRoles)}.{nameof(Read)}";
    }
}
