// ReSharper disable PropertyCanBeMadeInitOnly.Global Reason: Configuration / IOptions

namespace Gachnang.Core.Contexts;

/// <summary>
///     Represents the options for the migration of a <see cref="Microsoft.EntityFrameworkCore.DbContext" /> by the
///     <see cref="DbContextMigrator{TdbContext}" />.
/// </summary>
public sealed class DbContextMigrationOption
{
    /// <summary>Gets or sets a value indicating whether the migration should be executed on startup.</summary>
    public bool MigrateOnStartup { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether the migration should be retried.</summary>
    public bool RetryMigration { get; set; } = true;

    /// <summary>
    ///     Gets or sets the number of seconds to wait before retrying the migration when it fails and
    ///     <see cref="RetryMigration" /> is set to <see langword="true" />.
    /// </summary>
    public int RetryMigrationInSeconds { get; set; } = 10;
}
