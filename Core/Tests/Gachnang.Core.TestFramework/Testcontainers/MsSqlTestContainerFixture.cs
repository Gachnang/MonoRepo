using DotNet.Testcontainers.Images;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace Gachnang.Core.Testcontainers;

/// <summary>
///     Manages the one SQL Server container shared by every integration test of an xUnit collection. The container
///     starts once for the collection and is reused by all its classes; tests isolate themselves with their own database
///     (catalog) instead of their own container, so never more than one SQL Server instance runs at a time.
/// </summary>
public sealed class MsSqlTestContainerFixture : TestContainerFixture<MsSqlContainer>
{
    private static int _uniqueDatabaseCounter;

    /// <summary>Creates the fixture for the default SQL Server container.</summary>
    public MsSqlTestContainerFixture() : base(
        new MsSqlBuilder(new DockerImage("mcr.microsoft.com/mssql/server:2022-latest")).Build()) { }

    /// <summary>The connection string of the running instance; its own catalog is <c>master</c>.</summary>
    public string ConnectionString => Container.GetConnectionString();

    private static string GetUniqueDatabaseName()
    {
        return $"gachnang_{Interlocked.Increment(ref _uniqueDatabaseCounter)}";
    }

    /// <summary>The connection string to a dedicated database on the shared instance.</summary>
    /// <param name="database">The database (catalog) the returned connection string points to.</param>
    /// <returns>The connection string pointing at <paramref name="database" />.</returns>
    public string GetConnectionString(string database)
    {
        return new SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = database }.ConnectionString;
    }

    /// <summary>The connection string to a database no other test uses, created by the first <c>EnsureCreated</c>.</summary>
    /// <returns>The connection string pointing at a freshly generated catalog.</returns>
    public string GetUniqueConnectionString()
    {
        return GetConnectionString(GetUniqueDatabaseName());
    }

    /// <summary>
    ///     Creates an empty database (no tables) on the shared instance. Needed where a test asserts that a database is
    ///     reachable but unmigrated; without tables <c>CanConnect</c> stays true while all migrations stay pending.
    /// </summary>
    /// <returns>The connection string pointing at the newly created catalog.</returns>
    public async Task<string> CreateDatabaseAsync(CancellationToken ct = default)
    {
        string database = GetUniqueDatabaseName();

        await using SqlConnection connection = new(ConnectionString);
        await connection.OpenAsync(ct);
        await using SqlCommand command = connection.CreateCommand();
        command.CommandText = $"IF DB_ID(N'{database}') IS NULL BEGIN CREATE DATABASE [{database}] END";
        await command.ExecuteNonQueryAsync(ct);

        return GetConnectionString(database);
    }
}
