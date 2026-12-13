using System.Reflection;
using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;
using Gachnang.Core.Testcontainers;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth.Integration.Migrator;

/// <summary>Contains integration tests for the UrlShortenerRights migration.</summary>
[Collection("Auth.Database")]
public class UrlShortenerRightsMigrationTests
{
    private const string RightPrefix = "Gachnang.UrlShortener.Private.ShortUrls.";

    private readonly MsSqlTestContainerFixture _db;

    /// <summary>Initializes a new instance of the <see cref="UrlShortenerRightsMigrationTests" /> class.</summary>
    /// <param name="db">The fixture providing the database of the shared MS SQL test container.</param>
    public UrlShortenerRightsMigrationTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>
    ///     Tests the UrlShortenerRights migration and verifies that the short-url rights are created and granted to the
    ///     UrlShortenerPrivateRead and UrlShortenerPrivateWrite roles, that the Write role inherits the Read role, that no
    ///     user is granted either role, and that a repeated run over an already migrated database stays a no-op.
    /// </summary>
    [Fact(DisplayName = "UrlShortenerRightsMigration_ShouldCreateAndGrantShortUrlRights")]
    public async Task UrlShortenerRightsMigration_ShouldCreateAndGrantShortUrlRights_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider
            = await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRightManager rightManager = scope.ServiceProvider.GetRequiredService<IAuthRightManager>();
        IAuthRoleManager roleManager = scope.ServiceProvider.GetRequiredService<IAuthRoleManager>();

        Type migrationType = typeof(IAuthMigratorRunner)
            .Assembly.GetTypes()
            .Single(static type => string.Equals(type.Name, "UrlShortenerRights", StringComparison.Ordinal));
        object migration = ActivatorUtilities.CreateInstance(scope.ServiceProvider, migrationType);
        MethodInfo migrateMethod = migrationType.GetMethod("MigrateAsync")!;

        // Act
        await using (await uow.BeginAsync())
        {
            await (Task)migrateMethod.Invoke(migration, [CancellationToken.None])!;
            await uow.CommitAsync();
        }

        // Assert
        string[] allRights =
        [
            RightPrefix + "Create",
            RightPrefix + "Read",
            RightPrefix + "Update",
            RightPrefix + "Delete",
        ];

        IReadOnlyList<AuthRight> rights = (await rightManager.GetAuthRightByNamesAsync(allRights, true)).Value!;
        IReadOnlyList<AuthRole> roles = await roleManager.GetRolesAsync();

        AuthRole readRole
            = roles.Single(r => string.Equals(r.Name, "UrlShortenerPrivateRead", StringComparison.Ordinal));
        IReadOnlyList<AuthRoleRight> readGranted
            = (await rightManager.GetAuthRightsByRoleIdAsync(new(readRole.Id))).Value!;
        Assert.Contains(
            readGranted,
            rr => rr.AuthRightId ==
                rights.Single(r => string.Equals(r.RightName, RightPrefix + "Read", StringComparison.Ordinal)).Id);

        AuthRole writeRole = roles.Single(r => string.Equals(
            r.Name,
            "UrlShortenerPrivateWrite",
            StringComparison.Ordinal));
        IReadOnlyList<AuthRoleRight> writeGranted
            = (await rightManager.GetAuthRightsByRoleIdAsync(new(writeRole.Id))).Value!;
        foreach (string writeRightName in allRights.Where(static name => !name.EndsWith(
                     "Read",
                     StringComparison.Ordinal)))
        {
            AuthRight right = rights.Single(r => string.Equals(r.RightName, writeRightName, StringComparison.Ordinal));
            Assert.Contains(writeGranted, rr => rr.AuthRightId == right.Id);
        }

        // The Write role inherits the Read role; the seed's doc comment promises this edge.
        IReadOnlyList<AuthRoleRoleRight> writeInheritances
            = (await roleManager.GetAuthRoleRoleRightByChildAsync(new(writeRole.Id))).Value!;
        Assert.Contains(writeInheritances, rr => rr.ParentRoleId == readRole.Id);

        // No user is granted either seeded role; assignment happens only through administration.
        Assert.Empty(await uow.AuthUserRoles.GetByRoleIdAsync(readRole.Id));
        Assert.Empty(await uow.AuthUserRoles.GetByRoleIdAsync(writeRole.Id));

        // Act: a second run over an already migrated database.
        await using (await uow.BeginAsync())
        {
            await (Task)migrateMethod.Invoke(migration, [CancellationToken.None])!;
            await uow.CommitAsync();
        }

        // Assert: the second run creates no right twice and grants nothing twice.
        IReadOnlyList<AuthRight> rightsAfterRerun
            = (await rightManager.GetAuthRightByNamesAsync(allRights, true)).Value!;
        Assert.Equal(rights.Count, rightsAfterRerun.Count);
        Assert.Equal(readGranted.Count, (await rightManager.GetAuthRightsByRoleIdAsync(new(readRole.Id))).Value!.Count);
        Assert.Equal(
            writeGranted.Count,
            (await rightManager.GetAuthRightsByRoleIdAsync(new(writeRole.Id))).Value!.Count);
    }
}
