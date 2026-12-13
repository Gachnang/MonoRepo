using System.Diagnostics.CodeAnalysis;
using Gachnang.Core.Testcontainers;

namespace Gachnang.Auth.Integration;

/// <summary>xUnit collection definition associating the shared MS-SQL container fixture with Auth integration tests.</summary>
[CollectionDefinition("Auth.Database")]
[SuppressMessage(
    "CA1711",
    "CA1711",
    Justification = "xUnit collection definitions follow the *Collection naming convention.")]
public class AuthDatabaseCollection : ICollectionFixture<MsSqlTestContainerFixture> { }
