using Gachnang.Core.Testcontainers;

namespace Gachnang.UrlShortener.Integration;

/// <summary>xUnit collection definition associating the shared MS-SQL container fixture with UrlShortener integration tests.</summary>
[CollectionDefinition("UrlShortener.Database")]
public class UrlShortenerDatabaseCollection : ICollectionFixture<MsSqlTestContainerFixture>
{
}