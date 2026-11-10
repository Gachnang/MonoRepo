using Microsoft.Extensions.DependencyInjection;
using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Testcontainers;

namespace Gachnang.Auth.Integration.AuthRights;

/// <summary>Contains integration tests for <see cref="IAuthRightManager" />.</summary>
[Collection("Auth.Database")]
public class AuthRightManagerTests
{
    private readonly MsSqlTestContainerFixture _db;

    /// <summary>Initializes a new instance of the <see cref="AuthRightManagerTests" /> class.</summary>
    /// <param name="db">The fixture providing the database of the shared MS SQL test container.</param>
    public AuthRightManagerTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>Tests creation of a new authorization right and verifies the right is created with the expected name.</summary>
    [Fact(DisplayName = "CreateAuthRight_ShouldCreateNewRight")]
    public async Task CreateAuthRight_ShouldCreateNewRight_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRightManager rightManager = scope.ServiceProvider.GetRequiredService<IAuthRightManager>();

        // Act
        AuthRight createdRight;
        await using (await uow.BeginAsync())
        {
            // Create the new right
            createdRight = (await rightManager.CreateAuthRightAsync(new() { RightName = "TestRight" })).Value!;

            await uow.CommitAsync();
        }

        // Assert
        Assert.NotNull(createdRight);
        Assert.Equal("TestRight", createdRight.RightName);
    }

    /// <summary>Tests adding a right to a single role and verifies the created mappings.</summary>
    [Fact(DisplayName = "AddRightToRole_ShouldSaveAndCreatedMappings_SingleRole")]
    public async Task AddRightToRole_ShouldSaveAndCreatedMappings_SingleRole_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRoleManager roleManager = scope.ServiceProvider.GetRequiredService<IAuthRoleManager>();
        IAuthRightManager rightManager = scope.ServiceProvider.GetRequiredService<IAuthRightManager>();

        AuthRole role;
        AuthRight right;
        await using (await uow.BeginAsync())
        {
            role = new() { Name = "TestRole" };
            await roleManager.CreateAsync(role);
            right = (await rightManager.CreateAuthRightAsync(new() { RightName = "TestRight" })).Value!;

            await uow.CommitAsync();
        }

        // Act
        AuthRoleRight addedRoleRight;
        await using (await uow.BeginAsync())
        {
            // Add the right to the role
            addedRoleRight = (await rightManager.AddAuthRightToAuthRoleAsync(new(role.Id), right.Id)).Value!;
            await uow.CommitAsync();
        }

        // Assert
        IReadOnlyList<AuthRoleRight> rights = (await rightManager.GetAuthRightsByRoleIdAsync(new(role.Id))).Value!;
        IReadOnlyList<AuthRight> mappings = (await rightManager.GetAuthRightMappingsByRoleNameAsync(role.Name)).Value!;

        Assert.Equal(right.Id, addedRoleRight.AuthRightId);
        Assert.Equal(role.Id, addedRoleRight.AuthRoleId);

        Assert.Single(rights);
        Assert.Equal(right.Id, rights[0].AuthRightId);
        Assert.Equal(role.Id, rights[0].AuthRoleId);

        Assert.Single(mappings);
        Assert.Equal(right.Id, mappings[0].Id);
    }
}