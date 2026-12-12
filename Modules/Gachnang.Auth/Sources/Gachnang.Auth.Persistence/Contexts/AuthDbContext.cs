using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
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
using Gachnang.Core.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Gachnang.Auth.Contexts;

/// <summary>The database context for the <see cref="Auth" /> module.</summary>
[SuppressMessage(
    "ReSharper",
    "UnusedAutoPropertyAccessor.Global",
    Justification
        = "EF Core discovers and initializes the DbSet properties by reflection; the getters are consumed by the repositories' GetDbSet overrides (e.g. AuthApplicationRepository returns DbContext.AuthApplications).")]
public sealed class AuthDbContext : GachnangDbContext
{
    /// <summary>The schema used for the database tables in this context.</summary>
    public const string Schema = "Auth";

    /// <summary>Initializes a new instance of the <see cref="AuthDbContext" /> class.</summary>
    /// <param name="options">The options for this context.</param>
    public AuthDbContext(DbContextOptions<AuthDbContext> options) : base(options) { }

    /// <summary>Gets or sets the <see cref="DbSet{TEntity}" /> of Users.</summary>
    public DbSet<AuthUser> AuthUsers { get; set; }

    /// <summary>Gets or sets the <see cref="DbSet{TEntity}" /> of roles.</summary>
    public DbSet<AuthRole> AuthRoles { get; set; }

    /// <summary>Gets or sets the <see cref="DbSet{TEntity}" /> of role translations.</summary>
    public DbSet<AuthRoleTranslation> AuthRoleTranslations { get; set; }

    /// <summary>Gets or sets the <see cref="DbSet{TEntity}" /> of applications.</summary>
    public DbSet<AuthApplication> AuthApplications { get; set; }

    /// <summary>Gets or sets the <see cref="DbSet{TEntity}" /> of authorizations.</summary>
    public DbSet<AuthAuthorization> AuthAuthorizations { get; set; }

    /// <summary>Gets or sets the <see cref="DbSet{TEntity}" /> of scopes.</summary>
    public DbSet<AuthScope> AuthScopes { get; set; }

    /// <summary>Gets or sets the <see cref="DbSet{TEntity}" /> of tokens.</summary>
    public DbSet<AuthToken> AuthTokens { get; set; }

    /// <summary>Gets or sets the <see cref="DbSet{TEntity}" /> of tenants.</summary>
    public DbSet<AuthTenant> Tenants { get; set; }

    /// <summary>Gets or sets the <see cref="DbSet{TEntity}" /> of association between user and tenants.</summary>
    public DbSet<AuthUserTenant> AuthUserTenants { get; set; }

    /// <summary>Gets or sets the <see cref="DbSet{TEntity}" /> of rights.</summary>
    public DbSet<AuthRight> AuthRights { get; set; }

    /// <summary>Gets or sets the <see cref="DbSet{TEntity}" /> of roles rights.</summary>
    public DbSet<AuthRoleRight> AuthRoleRights { get; set; }

    /// <summary>Gets or sets the <see cref="DbSet{TEntity}" /> of role claims.</summary>
    public DbSet<AuthRoleClaim> AuthRoleClaims { get; set; }

    /// <summary>Gets or sets the <see cref="DbSet{TEntity}" /> of user roles.</summary>
    public DbSet<AuthUserRole> AuthUserRoles { get; set; }

    /// <summary>Gets or sets the <see cref="DbSet{TEntity}" /> of user claims.</summary>
    public DbSet<AuthUserClaim> AuthUserClaims { get; set; }

    /// <summary>Gets or sets the <see cref="DbSet{TEntity}" /> of user logins.</summary>
    public DbSet<AuthUserLogin> AuthUserLogins { get; set; }

    /// <summary>Gets or sets the <see cref="DbSet{TEntity}" /> of user tokens.</summary>
    public DbSet<AuthUserToken> AuthUserTokens { get; set; }

    /// <summary>Gets or sets the <see cref="DbSet{TEntity}" /> of the inheritance of between two role to inherit rights.</summary>
    public DbSet<AuthRoleRoleRight> AuthRoleRoleRights { get; set; }

    /// <summary>Gets or sets the <see cref="DbSet{TEntity}" /> of the mapped and resolved relation between role and right.</summary>
    public DbSet<AuthRoleRightMapping> AuthRoleRightMappings { get; set; }

    /// <summary>Gets or sets the <see cref="DbSet{TEntity}" /> of user-tenant-role associations.</summary>
    public DbSet<AuthUserTenantRole> AuthUserTenantRoles { get; set; }

    /// <summary>Gets or sets the <see cref="DbSet{TEntity}" /> of migrations.</summary>
    public DbSet<AuthMigration> AuthMigrations { get; set; }

    /// <summary>Gets or sets the <see cref="DbSet{TEntity}" /> of personal access tokens.</summary>
    public DbSet<AuthPersonalAccessToken> AuthPersonalAccessTokens { get; set; }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Set default schema for all entities
        modelBuilder.HasDefaultSchema(Schema);

        // Configure entities
        modelBuilder.ConfigureAuthApplications(DbContextMetadata, Schema);
        modelBuilder.ConfigureAuthAuthorizations(DbContextMetadata, Schema);
        modelBuilder.ConfigureAuthMigrations(DbContextMetadata, Schema);
        modelBuilder.ConfigureAuthPersonalAccessTokens(DbContextMetadata, Schema);
        modelBuilder.ConfigureAuthRights(DbContextMetadata, Schema);
        modelBuilder.ConfigureAuthRoles(DbContextMetadata, Schema);
        modelBuilder.ConfigureAuthScopes(DbContextMetadata, Schema);
        modelBuilder.ConfigureAuthTokens(DbContextMetadata, Schema);
        modelBuilder.ConfigureAuthUsers(DbContextMetadata, Schema);
        modelBuilder.ConfigureTenants(DbContextMetadata, Schema);
    }

    /// <inheritdoc />
    protected override LambdaExpression? CreateFilterExpression<TEntity>(LambdaExpression? previousExpression)
    {
        LambdaExpression? currentExpression = base.CreateFilterExpression<TEntity>(previousExpression);

        // AuthUser filtered by UserTenants
        if (typeof(TEntity).IsAssignableTo(typeof(AuthUser)))
        {
            Expression<Func<AuthUser, bool>> authUserTenantExpression = user =>
#pragma warning disable MA0020 // Using "Exists" method instead "Any" in expression tree: Does not work for EF Core
                !DatabaseFilters.OwnedByTenant.IsEnabled ||
                user.UserTenants.Any(userTenant => userTenant.TenantId == AuthenticationState.TenantId);
#pragma warning restore MA0020

            currentExpression = AndAlsoFilterExpression<TEntity>(authUserTenantExpression, currentExpression);
        }

        return currentExpression;
    }
}
