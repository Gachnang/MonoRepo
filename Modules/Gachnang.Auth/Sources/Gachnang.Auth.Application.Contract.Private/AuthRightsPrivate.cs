namespace Gachnang.Auth;

/// <summary>Contains constants for rights used in private part of the <see cref="Gachnang.Auth" /> module.</summary>
public static class AuthRightsPrivate
{
    /// <summary>Represents the prefix used for rights of this module.</summary>
    private const string RightPrefix = $"{nameof(Gachnang)}.{nameof(Auth)}.Private.";

    /// <summary>Gets all rights constants defined in this class and its nested classes.</summary>
    public static IEnumerable<string> AllRights()
    {
        yield return AuthApplications.Read;
        yield return AuthApplications.Create;
        yield return AuthApplications.Update;
        yield return AuthApplications.Delete;
        yield return AuthRights.Read;
        yield return AuthRights.Create;
        yield return AuthRights.Update;
        yield return AuthRights.Delete;
        yield return AuthRoleRights.Read;
        yield return AuthRoleRights.Create;
        yield return AuthRoleRights.Delete;
        yield return AuthRoleRoleRights.Read;
        yield return AuthRoleRoleRights.Create;
        yield return AuthRoleRoleRights.Delete;
        yield return AuthRoles.Read;
        yield return AuthRoles.Create;
        yield return AuthRoles.Update;
        yield return AuthRoles.Delete;
        yield return AuthRoles.Translation;
        yield return AuthRoleClaims.Read;
        yield return AuthRoleClaims.Create;
        yield return AuthRoleClaims.Delete;
        yield return AuthScopes.Read;
        yield return AuthScopes.Create;
        yield return AuthScopes.Update;
        yield return AuthScopes.Delete;
        yield return AuthUsers.Read;
        yield return AuthUsers.Create;
        yield return AuthUsers.Update;
        yield return AuthUsers.Delete;
        yield return AuthTenants.Read;
        yield return AuthTenants.Create;
        yield return AuthTenants.Update;
        yield return AuthTenants.Delete;
    }

    /// <summary>Rights for application entities.</summary>
    public static class AuthApplications
    {
        /// <summary>Right to read application entities.</summary>
        public const string Read = $"{RightPrefix}{nameof(AuthApplications)}.{nameof(Read)}";

        /// <summary>Right to create application entities.</summary>
        public const string Create = $"{RightPrefix}{nameof(AuthApplications)}.{nameof(Create)}";

        /// <summary>Right to update application entities.</summary>
        public const string Update = $"{RightPrefix}{nameof(AuthApplications)}.{nameof(Update)}";

        /// <summary>Right to delete application entities.</summary>
        public const string Delete = $"{RightPrefix}{nameof(AuthApplications)}.{nameof(Delete)}";
    }

    /// <summary>Rights for <see cref="Gachnang.Auth.AuthRights.AuthRightDto" />.</summary>
    public static class AuthRights
    {
        /// <summary>Right to read <see cref="Gachnang.Auth.AuthRights.AuthRightDto" />.</summary>
        public const string Read = $"{RightPrefix}{nameof(AuthRights)}.{nameof(Read)}";

        /// <summary>Right to create <see cref="Gachnang.Auth.AuthRights.AuthRightDto" />.</summary>
        public const string Create = $"{RightPrefix}{nameof(AuthRights)}.{nameof(Create)}";

        /// <summary>Right to update <see cref="Gachnang.Auth.AuthRights.AuthRightDto" />.</summary>
        public const string Update = $"{RightPrefix}{nameof(AuthRights)}.{nameof(Update)}";

        /// <summary>Right to delete <see cref="Gachnang.Auth.AuthRights.AuthRightDto" />.</summary>
        public const string Delete = $"{RightPrefix}{nameof(AuthRights)}.{nameof(Delete)}";
    }

    /// <summary>Rights for <see cref="Gachnang.Auth.AuthRights.AuthRoleRightDto" />.</summary>
    public static class AuthRoleRights
    {
        /// <summary>Right to read <see cref="Gachnang.Auth.AuthRights.AuthRoleRightDto" />.</summary>
        public const string Read = $"{RightPrefix}{nameof(AuthRoleRights)}.{nameof(Read)}";

        /// <summary>Right to create <see cref="Gachnang.Auth.AuthRights.AuthRoleRightDto" />.</summary>
        public const string Create = $"{RightPrefix}{nameof(AuthRoleRights)}.{nameof(Create)}";

        /// <summary>Right to delete <see cref="Gachnang.Auth.AuthRights.AuthRoleRightDto" />.</summary>
        public const string Delete = $"{RightPrefix}{nameof(AuthRoleRights)}.{nameof(Delete)}";
    }

    /// <summary>Rights for <see cref="Gachnang.Auth.AuthRights.AuthRoleRoleRightDto" />.</summary>
    public static class AuthRoleRoleRights
    {
        /// <summary>Right to read <see cref="Gachnang.Auth.AuthRights.AuthRoleRoleRightDto" />.</summary>
        public const string Read = $"{RightPrefix}{nameof(AuthRoleRoleRights)}.{nameof(Read)}";

        /// <summary>Right to create <see cref="Gachnang.Auth.AuthRights.AuthRoleRoleRightDto" />.</summary>
        public const string Create = $"{RightPrefix}{nameof(AuthRoleRoleRights)}.{nameof(Create)}";

        /// <summary>Right to delete <see cref="Gachnang.Auth.AuthRights.AuthRoleRoleRightDto" />.</summary>
        public const string Delete = $"{RightPrefix}{nameof(AuthRoleRoleRights)}.{nameof(Delete)}";
    }

    /// <summary>Rights for <see cref="Gachnang.Auth.AuthRoles.AuthRoleDto" />.</summary>
    public static class AuthRoles
    {
        /// <summary>Right to read <see cref="Gachnang.Auth.AuthRoles.AuthRoleDto" />.</summary>
        public const string Read = $"{RightPrefix}{nameof(AuthRoles)}.{nameof(Read)}";

        /// <summary>Right to create <see cref="Gachnang.Auth.AuthRoles.AuthRoleDto" />.</summary>
        public const string Create = $"{RightPrefix}{nameof(AuthRoles)}.{nameof(Create)}";

        /// <summary>Right to update <see cref="Gachnang.Auth.AuthRoles.AuthRoleDto" />.</summary>
        public const string Update = $"{RightPrefix}{nameof(AuthRoles)}.{nameof(Update)}";

        /// <summary>Right to delete <see cref="Gachnang.Auth.AuthRoles.AuthRoleDto" />.</summary>
        public const string Delete = $"{RightPrefix}{nameof(AuthRoles)}.{nameof(Delete)}";

        /// <summary>Right to create, update and delete <see cref="Gachnang.Auth.AuthRoles.AuthRoleTranslationDto" />.</summary>
        public const string Translation = $"{RightPrefix}{nameof(AuthRoles)}.{nameof(Translation)}";
    }

    /// <summary>Rights for role claim management.</summary>
    public static class AuthRoleClaims
    {
        /// <summary>Right to read role claims.</summary>
        public const string Read = $"{RightPrefix}{nameof(AuthRoleClaims)}.{nameof(Read)}";

        /// <summary>Right to create role claims.</summary>
        public const string Create = $"{RightPrefix}{nameof(AuthRoleClaims)}.{nameof(Create)}";

        /// <summary>Right to delete role claims.</summary>
        public const string Delete = $"{RightPrefix}{nameof(AuthRoleClaims)}.{nameof(Delete)}";
    }

    /// <summary>Rights for scope management.</summary>
    public static class AuthScopes
    {
        /// <summary>Right to read scopes.</summary>
        public const string Read = $"{RightPrefix}{nameof(AuthScopes)}.{nameof(Read)}";

        /// <summary>Right to create scopes.</summary>
        public const string Create = $"{RightPrefix}{nameof(AuthScopes)}.{nameof(Create)}";

        /// <summary>Right to update scopes.</summary>
        public const string Update = $"{RightPrefix}{nameof(AuthScopes)}.{nameof(Update)}";

        /// <summary>Right to delete scopes.</summary>
        public const string Delete = $"{RightPrefix}{nameof(AuthScopes)}.{nameof(Delete)}";
    }

    /// <summary>Rights for user management.</summary>
    public static class AuthUsers
    {
        /// <summary>Right to read users.</summary>
        public const string Read = $"{RightPrefix}{nameof(AuthUsers)}.{nameof(Read)}";

        /// <summary>Right to create users.</summary>
        public const string Create = $"{RightPrefix}{nameof(AuthUsers)}.{nameof(Create)}";

        /// <summary>Right to update users.</summary>
        public const string Update = $"{RightPrefix}{nameof(AuthUsers)}.{nameof(Update)}";

        /// <summary>Right to delete users.</summary>
        public const string Delete = $"{RightPrefix}{nameof(AuthUsers)}.{nameof(Delete)}";
    }

    /// <summary>Rights for tenant management.</summary>
    public static class AuthTenants
    {
        /// <summary>Right to read tenants.</summary>
        public const string Read = $"{RightPrefix}{nameof(AuthTenants)}.{nameof(Read)}";

        /// <summary>Right to create tenants.</summary>
        public const string Create = $"{RightPrefix}{nameof(AuthTenants)}.{nameof(Create)}";

        /// <summary>Right to update tenants.</summary>
        public const string Update = $"{RightPrefix}{nameof(AuthTenants)}.{nameof(Update)}";

        /// <summary>Right to delete tenants.</summary>
        public const string Delete = $"{RightPrefix}{nameof(AuthTenants)}.{nameof(Delete)}";
    }
}
