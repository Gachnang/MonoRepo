using System.Diagnostics.CodeAnalysis;
using Gachnang.Core.Testcontainers;

namespace Gachnang.UrlShortener.Integration;

/// <summary>
///     xUnit collection definition associating the shared MS-SQL container fixture with UrlShortener integration
///     tests.
/// </summary>
[CollectionDefinition("UrlShortener.Database")]
[SuppressMessage(
    "CA1711",
    "CA1711",
    Justification = "xUnit collection definitions follow the *Collection naming convention.")]
public class UrlShortenerDatabaseCollection : ICollectionFixture<MsSqlTestContainerFixture> { }
