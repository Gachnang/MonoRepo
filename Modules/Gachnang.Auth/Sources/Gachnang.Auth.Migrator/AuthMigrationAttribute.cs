namespace Gachnang.Auth;

[AttributeUsage(AttributeTargets.Class)]
internal sealed class AuthMigrationAttribute : Attribute
{
    /// <summary>Creates a new instance of this attribute.</summary>
    /// <param name="migrationName">The migration identifier.</param>
    /// <param name="alwaysRun">
    ///     Runs the migration always, regardless if it is already run in the past. Useful for syncing,
    ///     validation or repairs.
    /// </param>
    public AuthMigrationAttribute(string migrationName, bool alwaysRun = false)
    {
        if (string.IsNullOrEmpty(migrationName))
        {
            throw new ArgumentException("Migration name cannot be null or empty.", nameof(migrationName));
        }

        MigrationName = migrationName;
        AlwaysRun = alwaysRun;
    }

    /// <summary>The migration name.</summary>
    public string MigrationName { get; }

    /// <summary>Get value indicating whether the migration should always run, even if it has been applied before.
    ///     <para>Useful for syncing, validation or repairs.</para>
    /// </summary>
    public bool AlwaysRun { get; }
}
