using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;
using Gachnang.Core.Testcontainers;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth.Integration.AuthRights;

/// <summary>Tests that the name of a soft-deleted right or role becomes reusable.</summary>
[Collection("Auth.Database")]
public class DeletedNameReuseTests
{
    private readonly MsSqlTestContainerFixture _db;

    /// <summary>Initializes a new instance of the <see cref="DeletedNameReuseTests" /> class.</summary>
    /// <param name="db">The fixture providing the database of the shared MS SQL test container.</param>
    public DeletedNameReuseTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>Tests that a right name can be used again after the right with that name got deleted.</summary>
    [Fact(DisplayName = "CreateAuthRight_DeletedName_IsReusable")]
    public async Task CreateAuthRight_DeletedName_IsReusable_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider
            = await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRightManager rightManager = scope.ServiceProvider.GetRequiredService<IAuthRightManager>();

        AuthRight right;
        await using (await uow.BeginAsync())
        {
            right = (await rightManager.CreateAuthRightAsync(new() { RightName = "Reusable.Right" })).Value!;
            await uow.CommitAsync();
        }

        // Act
        await using (await uow.BeginAsync())
        {
            await rightManager.DeleteAuthRightAsync(right);
            await uow.CommitAsync();
        }

        // Assert
        Assert.False((await rightManager.ExistsAuthRightWithNameAsync("Reusable.Right")).Value);

        await using (await uow.BeginAsync())
        {
            AuthRight recreated = (await rightManager.CreateAuthRightAsync(new() { RightName = "Reusable.Right" }))
                .Value!;
            await uow.CommitAsync();

            Assert.NotEqual(right.Id, recreated.Id);
        }
    }

    /// <summary>Tests that a role name can be used again after the role with that name got deleted.</summary>
    [Fact(DisplayName = "CreateAuthRole_DeletedName_IsReusable")]
    public async Task CreateAuthRole_DeletedName_IsReusable_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider
            = await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRoleManager roleManager = scope.ServiceProvider.GetRequiredService<IAuthRoleManager>();

        AuthRole role = new() { Name = "ReusableRole" };
        await using (await uow.BeginAsync())
        {
            await roleManager.CreateAsync(role);
            await uow.CommitAsync();
        }

        // Act
        await using (await uow.BeginAsync())
        {
            await uow.AuthRoles.RemoveAsync(role);
            await uow.CommitAsync();
        }

        // Assert
        Assert.False((await roleManager.ExistsAuthRoleWithNameAsync("ReusableRole")).Value);

        AuthRole recreated = new() { Name = "ReusableRole" };
        await using (await uow.BeginAsync())
        {
            await roleManager.CreateAsync(recreated);
            await uow.CommitAsync();

            Assert.NotEqual(role.Id, recreated.Id);
        }
    }

    /// <summary>Tests that a living right or role keeps its name reserved, only the deleted one becomes reusable.</summary>
    [Fact(DisplayName = "Exists_LivingName_IsStillTaken")]
    public async Task Exists_LivingName_IsStillTaken_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider
            = await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRightManager rightManager = scope.ServiceProvider.GetRequiredService<IAuthRightManager>();
        IAuthRoleManager roleManager = scope.ServiceProvider.GetRequiredService<IAuthRoleManager>();

        await using (await uow.BeginAsync())
        {
            Assert.True((await rightManager.CreateAuthRightAsync(new() { RightName = "Taken.Right" })).IsSuccess);
            await roleManager.CreateAsync(new() { Name = "TakenRole" });
            await uow.CommitAsync();
        }

        // Act + Assert: the name stays taken while the row lives, and identity refuses a duplicate role
        IdentityResult duplicateRole;
        await using (await uow.BeginAsync())
        {
            duplicateRole = await roleManager.CreateAsync(new() { Name = "TakenRole" });
            await uow.CommitAsync();
        }

        Assert.True((await rightManager.ExistsAuthRightWithNameAsync("Taken.Right")).Value);
        Assert.True((await roleManager.ExistsAuthRoleWithNameAsync("TakenRole")).Value);
        Assert.Contains(
            duplicateRole.Errors,
            error => string.Equals(error.Code, "DuplicateRoleName", StringComparison.Ordinal));
    }
}
