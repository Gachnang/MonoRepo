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
using Gachnang.Auth.Contexts;
using Gachnang.Core.Caching;
using Gachnang.Core.Filters;
using Gachnang.Core.Triggers;
using Gachnang.Core.UnitOfWorks;
using Microsoft.Extensions.Logging;

namespace Gachnang.Auth;

internal sealed class AuthUnitOfWork : UnitOfWork<AuthDbContext>, IAuthUnitOfWork
{
    private IAuthApplicationRepository? _authApplications;
    private IAuthAuthorizationRepository? _authAuthorizations;
    private IAuthMigrationRepository? _authMigrations;
    private IAuthPersonalAccessTokenRepository? _authPersonalAccessTokens;
    private IAuthRoleClaimRepository? _authRoleClaims;
    private IAuthRoleRightMappingRepository? _authRoleRightMappings;
    private IAuthRoleRightRepository? _authRoleRights;
    private IAuthRoleRoleRightRepository? _authRoleRoleRights;
    private IAuthRoleTranslationRepository? _authRoleTranslations;
    private IAuthRoleRepository? _authRoles;
    private IAuthScopeRepository? _authScopes;
    private IAuthTokenRepository? _authTokens;
    private IAuthUserClaimRepository? _authUserClaims;
    private IAuthUserLoginRepository? _authUserLogins;
    private IAuthUserRoleRepository? _authUserRoles;
    private IAuthUserTenantRoleRepository? _authUserTenantRoles;
    private IAuthUserTenantRepository? _authUserTenants;
    private IAuthUserTokenRepository? _authUserTokens;
    private IAuthUserRepository? _authUsers;
    private IAuthRightRepository? _rights;
    private IAuthTenantRepository? _tenants;

    /// <inheritdoc />
    public AuthUnitOfWork(
        AuthDbContext dbContext,
        IDatabaseFilters databaseFilters,
        IDatabaseTriggers databaseTriggers,
        ICacheTransaction cache,
        ILoggerFactory loggerFactory) : base(dbContext, databaseFilters, databaseTriggers, cache, loggerFactory) { }

    /// <inheritdoc />
    public IAuthRightRepository AuthRights => _rights ??= new AuthRightRepository(
        DbContext,
        LoggerFactory.CreateLogger<AuthRightRepository>());

    /// <inheritdoc />
    public IAuthRoleRepository AuthRoles => _authRoles ??= new AuthRoleRepository(
        DbContext,
        LoggerFactory.CreateLogger<AuthRoleRepository>());

    /// <inheritdoc />
    public IAuthRoleRightMappingRepository AuthRoleRightMappings => _authRoleRightMappings
        ??= new AuthRoleRightMappingRepository(DbContext, LoggerFactory.CreateLogger<AuthRoleRightMappingRepository>());

    /// <inheritdoc />
    public IAuthRoleRoleRightRepository AuthRoleRoleRights => _authRoleRoleRights ??= new AuthRoleRoleRightRepository(
        DbContext,
        LoggerFactory.CreateLogger<AuthRoleRoleRightRepository>());

    /// <inheritdoc />
    public IAuthRoleTranslationRepository AuthRoleTranslations => _authRoleTranslations
        ??= new AuthRoleTranslationRepository(DbContext, LoggerFactory.CreateLogger<AuthRoleTranslationRepository>());

    /// <inheritdoc />
    public IAuthRoleRightRepository AuthRoleRights => _authRoleRights ??= new AuthRoleRightRepository(
        DbContext,
        LoggerFactory.CreateLogger<AuthRoleRightRepository>());

    /// <inheritdoc />
    public IAuthTenantRepository AuthTenants => _tenants ??= new AuthTenantRepository(
        DbContext,
        LoggerFactory.CreateLogger<AuthTenantRepository>());

    /// <inheritdoc />
    public IAuthUserRepository AuthUsers => _authUsers ??= new AuthUserRepository(
        DbContext,
        LoggerFactory.CreateLogger<AuthUserRepository>());

    /// <inheritdoc />
    public IAuthUserClaimRepository AuthUserClaims => _authUserClaims ??= new AuthUserClaimRepository(
        DbContext,
        LoggerFactory.CreateLogger<AuthUserClaimRepository>());

    /// <inheritdoc />
    public IAuthUserTokenRepository AuthUserTokens => _authUserTokens ??= new AuthUserTokenRepository(
        DbContext,
        LoggerFactory.CreateLogger<AuthUserTokenRepository>());

    /// <inheritdoc />
    public IAuthApplicationRepository AuthApplications => _authApplications ??= new AuthApplicationRepository(
        DbContext,
        LoggerFactory.CreateLogger<AuthApplicationRepository>());

    /// <inheritdoc />
    public IAuthAuthorizationRepository AuthAuthorizations => _authAuthorizations ??= new AuthAuthorizationRepository(
        DbContext,
        LoggerFactory.CreateLogger<AuthAuthorizationRepository>());

    /// <inheritdoc />
    public IAuthRoleClaimRepository AuthRoleClaims => _authRoleClaims ??= new AuthRoleClaimRepository(
        DbContext,
        LoggerFactory.CreateLogger<AuthRoleClaimRepository>());

    /// <inheritdoc />
    public IAuthScopeRepository AuthScopes => _authScopes ??= new AuthScopeRepository(
        DbContext,
        LoggerFactory.CreateLogger<AuthScopeRepository>());

    /// <inheritdoc />
    public IAuthTokenRepository AuthTokens => _authTokens ??= new AuthTokenRepository(
        DbContext,
        LoggerFactory.CreateLogger<AuthTokenRepository>());

    /// <inheritdoc />
    public IAuthUserTenantRepository AuthUserTenants => _authUserTenants ??= new AuthUserTenantRepository(
        DbContext,
        LoggerFactory.CreateLogger<AuthUserTenantRepository>());

    /// <inheritdoc />
    public IAuthUserTenantRoleRepository AuthUserTenantRoles => _authUserTenantRoles
        ??= new AuthUserTenantRoleRepository(DbContext, LoggerFactory.CreateLogger<AuthUserTenantRoleRepository>());

    /// <inheritdoc />
    public IAuthUserLoginRepository AuthUserLogins => _authUserLogins ??= new AuthUserLoginRepository(
        DbContext,
        LoggerFactory.CreateLogger<AuthUserLoginRepository>());

    /// <inheritdoc />
    public IAuthUserRoleRepository AuthUserRoles => _authUserRoles ??= new AuthUserRoleRepository(
        DbContext,
        LoggerFactory.CreateLogger<AuthUserRoleRepository>());

    /// <inheritdoc />
    public IAuthMigrationRepository AuthMigrations => _authMigrations ??= new AuthMigrationRepository(
        DbContext,
        LoggerFactory.CreateLogger<AuthMigrationRepository>());

    /// <inheritdoc />
    public IAuthPersonalAccessTokenRepository AuthPersonalAccessTokens => _authPersonalAccessTokens
        ??= new AuthPersonalAccessTokenRepository(
            DbContext,
            LoggerFactory.CreateLogger<AuthPersonalAccessTokenRepository>());
}
