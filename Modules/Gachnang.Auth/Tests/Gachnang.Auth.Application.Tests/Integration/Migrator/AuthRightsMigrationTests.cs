using System.Reflection;
using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;
using Gachnang.Core.Testcontainers;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth.Integration.Migrator;

/// <summary>Contains integration tests for the AuthRights migration.</summary>
[Collection("Auth.Database")]
public class AuthRightsMigrationTests
{
    private readonly MsSqlTestContainerFixture _db;

    /// <summary>Initializes a new instance of the <see cref="AuthRightsMigrationTests" /> class.</summary>
    /// <param name="db">The fixture providing the database of the shared MS SQL test container.</param>
    public AuthRightsMigrationTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>
    ///     Tests the AuthRights migration and verifies that the user and tenant rights are created and granted to the
    ///     private read and write roles, and that a repeated run over an already migrated database stays a no-op.
    /// </summary>
    [Fact(DisplayName = "AuthRightsMigration_ShouldCreateAndGrantUserAndTenantRights")]
    public async Task AuthRightsMigration_ShouldCreateAndGrantUserAndTenantRights_Async()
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
            .Single(static type => string.Equals(type.Name, "AuthRights", StringComparison.Ordinal));
        object migration = ActivatorUtilities.CreateInstance(scope.ServiceProvider, migrationType);
        MethodInfo migrateMethod = migrationType.GetMethod("MigrateAsync")!;

        // Act
        await using (await uow.BeginAsync())
        {
            await (Task)migrateMethod.Invoke(migration, [CancellationToken.None])!;
            await uow.CommitAsync();
        }

        // Assert
        IReadOnlyList<AuthRight> rights
            = (await rightManager.GetAuthRightByNamesAsync(AuthRightsPrivate.AllRights(), true)).Value!;
        IReadOnlyList<AuthRole> roles = await roleManager.GetRolesAsync();

        string[] readRightNames = [AuthRightsPrivate.AuthUsers.Read, AuthRightsPrivate.AuthTenants.Read];
        string[] writeRightNames =
        [
            AuthRightsPrivate.AuthUsers.Create,
            AuthRightsPrivate.AuthUsers.Update,
            AuthRightsPrivate.AuthUsers.Delete,
            AuthRightsPrivate.AuthTenants.Create,
            AuthRightsPrivate.AuthTenants.Update,
            AuthRightsPrivate.AuthTenants.Delete,
        ];

        AuthRole readRole = roles.Single(r => string.Equals(r.Name, "AuthPrivateRead", StringComparison.Ordinal));
        IReadOnlyList<AuthRoleRight> readGranted
            = (await rightManager.GetAuthRightsByRoleIdAsync(new(readRole.Id))).Value!;
        foreach (string rightName in readRightNames)
        {
            AuthRight right = rights.Single(r => string.Equals(r.RightName, rightName, StringComparison.Ordinal));
            Assert.Contains(readGranted, rr => rr.AuthRightId == right.Id);
        }

        AuthRole writeRole = roles.Single(r => string.Equals(r.Name, "AuthPrivateWrite", StringComparison.Ordinal));
        IReadOnlyList<AuthRoleRight> writeGranted
            = (await rightManager.GetAuthRightsByRoleIdAsync(new(writeRole.Id))).Value!;
        foreach (string rightName in writeRightNames)
        {
            AuthRight right = rights.Single(r => string.Equals(r.RightName, rightName, StringComparison.Ordinal));
            Assert.Contains(writeGranted, rr => rr.AuthRightId == right.Id);
        }

        // Act: a second run over an already migrated database.
        await using (await uow.BeginAsync())
        {
            await (Task)migrateMethod.Invoke(migration, [CancellationToken.None])!;
            await uow.CommitAsync();
        }

        // Assert: the second run creates no right twice and grants nothing twice.
        IReadOnlyList<AuthRight> rightsAfterRerun
            = (await rightManager.GetAuthRightByNamesAsync(AuthRightsPrivate.AllRights(), true)).Value!;
        Assert.Equal(rights.Count, rightsAfterRerun.Count);
        Assert.Equal(readGranted.Count, (await rightManager.GetAuthRightsByRoleIdAsync(new(readRole.Id))).Value!.Count);
        Assert.Equal(
            writeGranted.Count,
            (await rightManager.GetAuthRightsByRoleIdAsync(new(writeRole.Id))).Value!.Count);
    }
}
