using Gachnang.Core.Testcontainers;

#pragma warning disable MA0048 , CA1711

namespace Gachnang.Core.Integration;

/// <summary>
///     xUnit collection definition associating the shared MS-SQL container fixture with all database integration
///     tests.
/// </summary>
[CollectionDefinition("Database")]
public class DatabaseCollection : ICollectionFixture<MsSqlTestContainerFixture> { }
