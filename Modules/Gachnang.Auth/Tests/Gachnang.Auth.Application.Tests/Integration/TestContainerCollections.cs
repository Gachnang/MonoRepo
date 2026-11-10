using Gachnang.Core.Testcontainers;

namespace Gachnang.Auth.Integration;

/// <summary>xUnit collection definition associating the shared MS-SQL container fixture with Auth integration tests.</summary>
[CollectionDefinition("Auth.Database")]
public class AuthDatabaseCollection : ICollectionFixture<MsSqlTestContainerFixture>
{
}