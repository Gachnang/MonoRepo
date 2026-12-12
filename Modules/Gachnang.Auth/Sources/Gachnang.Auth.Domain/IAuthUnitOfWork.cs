using Gachnang.Auth.AuthApplications;
using Gachnang.Auth.AuthAuthorizations;
using Gachnang.Auth.AuthMigrations;
using Gachnang.Auth.AuthPersonalAccessTokens;
using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthScopes;
using Gachnang.Auth.AuthTenants;
using Gachnang.Auth.AuthTokens;
using Gachnang.Auth.AuthUsers;
using Gachnang.Core.UnitOfWorks;

namespace Gachnang.Auth;

/// <summary>Represents the unit of work for the Auth module.</summary>
public interface IAuthUnitOfWork : IUnitOfWork
{
    /// <summary>Gets the rights repository.</summary>
    IAuthRightRepository AuthRights { get; }

    /// <summary>Gets the roles repository.</summary>
    IAuthRoleRepository AuthRoles { get; }

    /// <summary>Gets the repository for managing the mapped and resolved relation between role and right.</summary>
    IAuthRoleRightMappingRepository AuthRoleRightMappings { get; }

    /// <summary>Gets the authRoleRights repository, representing Role-Right-Association.</summary>
    IAuthRoleRightRepository AuthRoleRights { get; }

    /// <summary>Gets the repository for managing the inheritance of between two role to inherit rights.</summary>
    IAuthRoleRoleRightRepository AuthRoleRoleRights { get; }

    /// <summary>Gets the role translations repository.</summary>
    IAuthRoleTranslationRepository AuthRoleTranslations { get; }

    /// <summary>Gets the tenant repository.</summary>
    IAuthTenantRepository AuthTenants { get; }

    /// <summary>Gets the users repository.</summary>
    IAuthUserRepository AuthUsers { get; }

    /// <summary>Gets the userRoles repository, representing User-Role-Association.</summary>
    IAuthUserRoleRepository AuthUserRoles { get; }

    /// <summary>Gets the userClaims repository, representing User-Claim-Association.</summary>
    IAuthUserClaimRepository AuthUserClaims { get; }

    /// <summary>Gets the userTokens repository.</summary>
    IAuthUserTokenRepository AuthUserTokens { get; }

    /// <summary>Gets the applications repository.</summary>
    IAuthApplicationRepository AuthApplications { get; }

    /// <summary>Gets the authorizations repository.</summary>
    IAuthAuthorizationRepository AuthAuthorizations { get; }

    /// <summary>Gets the role claims repository.</summary>
    IAuthRoleClaimRepository AuthRoleClaims { get; }

    /// <summary>Gets the scopes repository.</summary>
    IAuthScopeRepository AuthScopes { get; }

    /// <summary>Gets the tokens repository.</summary>
    IAuthTokenRepository AuthTokens { get; }

    /// <summary>Gets the userTenants repository, representing User-Tenant-Association.</summary>
    IAuthUserTenantRepository AuthUserTenants { get; }

    /// <summary>Gets the userTenantRoles repository, representing User-Tenant-Role-Association.</summary>
    IAuthUserTenantRoleRepository AuthUserTenantRoles { get; }

    /// <summary>Gets the user logins repository.</summary>
    IAuthUserLoginRepository AuthUserLogins { get; }

    /// <summary>Gets the migrations repository.</summary>
    IAuthMigrationRepository AuthMigrations { get; }

    /// <summary>Gets the personal access tokens repository.</summary>
    IAuthPersonalAccessTokenRepository AuthPersonalAccessTokens { get; }
}
