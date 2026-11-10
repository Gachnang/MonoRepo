namespace Gachnang.Auth;

/// <summary>Represents a runner for migrations in the authentication module.</summary>
public interface IAuthMigratorRunner
{
    /// <summary>Executes the migration process for seeding data for rights, roles, user, tenants or other entities.</summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<bool> MigrateAsync(CancellationToken cancellationToken = default);
}