namespace Gachnang.Auth;

/// <summary>Represents a migration that can be executed asynchronously.</summary>
internal interface IAuthMigration
{
    /// <summary>Executes the migration process for seeding data for rights, roles, user, tenants or other entities.</summary>
    /// <remarks>
    ///     The <see cref="IAuthUnitOfWork" /> will already began a transaction before this method is called. This allows
    ///     to add additional data to the transaction.
    /// </remarks>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task MigrateAsync(CancellationToken cancellationToken = default);
}
