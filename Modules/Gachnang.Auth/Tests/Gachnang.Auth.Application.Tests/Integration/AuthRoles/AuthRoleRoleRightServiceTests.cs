using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;
using Gachnang.Core;
using Gachnang.Core.Identity;
using Gachnang.Core.Problems;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Testcontainers;
using Gachnang.Core.Types;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth.Integration.AuthRoles;

/// <summary>Contains integration tests for <see cref="IAuthRoleRoleRightServicePrivate" />.</summary>
[Collection("Auth.Database")]
public class AuthRoleRoleRightServiceTests
{
    private readonly MsSqlTestContainerFixture _db;

    /// <summary>Initializes a new instance of the <see cref="AuthRoleRoleRightServiceTests" /> class.</summary>
    /// <param name="db">The database fixture.</param>
    public AuthRoleRoleRightServiceTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>
    ///     Tests that the manager keeps the materialized right mappings in sync on its own: a caller that does not go
    ///     through the service - like the migrator - must not be able to leave the permission table behind the hierarchy.
    /// </summary>
    [Fact(DisplayName = "AddInheritance_WithoutGoingThroughTheService_SyncsTheInheritedRights")]
    public async Task AddInheritance_WithoutGoingThroughTheService_SyncsTheInheritedRights_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider
            = await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRoleManager roleManager = scope.ServiceProvider.GetRequiredService<IAuthRoleManager>();
        IAuthRightManager rightManager = scope.ServiceProvider.GetRequiredService<IAuthRightManager>();

        AuthRole parent;
        AuthRole child;
        AuthRight parentRight;
        await using (await uow.BeginAsync())
        {
            parent = new() { Name = nameof(parent) };
            await roleManager.CreateAsync(parent);
            child = new() { Name = nameof(child) };
            await roleManager.CreateAsync(child);
            parentRight = (await rightManager.CreateAuthRightAsync(new() { RightName = nameof(parentRight) })).Value!;

            await uow.CommitAsync();
        }

        await using (await uow.BeginAsync())
        {
            await rightManager.AddAuthRightToAuthRoleAsync(new(parent.Id), parentRight.Id);
            await uow.CommitAsync();
        }

        // Act: the manager alone adds the inheritance, no service in between.
        await using (await uow.BeginAsync())
        {
            Result<AuthRoleRoleRight, Problem> inherited
                = await roleManager.AddInheritanceAsync(new(parent.Id), new(child.Id));
            Assert.True(inherited.IsSuccess, "Expected the inheritance to be accepted.");

            await uow.CommitAsync();
        }

        // Assert: the materialized rights of the child contain the right of its new parent.
        IReadOnlyList<AuthRight> childRights
            = (await rightManager.GetAuthRightMappingsByRoleNameAsync(child.Name)).Value!;
        Assert.Contains(childRights, r => string.Equals(r.RightName, parentRight.RightName, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Tests that the manager itself refuses an inheritance which would close a loop, because a cycle makes the
    ///     effective rights of every role on it incomputable.
    /// </summary>
    [Fact(DisplayName = "AddInheritance_ClosingALoop_IsRejectedByTheManager")]
    public async Task AddInheritance_ClosingALoop_IsRejectedByTheManager_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider
            = await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRoleManager roleManager = scope.ServiceProvider.GetRequiredService<IAuthRoleManager>();

        AuthRole first;
        AuthRole second;
        await using (await uow.BeginAsync())
        {
            first = new() { Name = nameof(first) };
            await roleManager.CreateAsync(first);
            second = new() { Name = nameof(second) };
            await roleManager.CreateAsync(second);

            await uow.CommitAsync();
        }

        AuthRoleId firstId = new(first.Id);
        AuthRoleId secondId = new(second.Id);
        await using (await uow.BeginAsync())
        {
            Assert.True((await roleManager.AddInheritanceAsync(firstId, secondId)).IsSuccess);

            await uow.CommitAsync();
        }

        // Act: the other way around would make each role its own ancestor.
        Result<AuthRoleRoleRight, Problem> closing;
        await using (await uow.BeginAsync())
        {
            closing = await roleManager.AddInheritanceAsync(secondId, firstId);

            await uow.CommitAsync();
        }

        // Assert
        Assert.True(closing.IsFaulted, "Expected the loop to be refused.");
        await using (await uow.BeginAsync())
        {
            AuthRoleRoleRight? relation = await uow.AuthRoleRoleRights.GetByParentRoleIdAndChildRoleIdAsync(
                second.Id,
                first.Id,
                true,
                CancellationToken.None);

            Assert.Null(relation);

            await uow.CommitAsync();
        }
    }

    /// <summary>Tests adding rights to multiple roles and role-to-role mappings, verifying all associations and mappings.</summary>
    [Fact(DisplayName = "AddRightToRole_ShouldSaveAndCreatedMappings_MultyRoles")]
    public async Task AddRightToRole_ShouldSaveAndCreatedMappings_MultyRoles_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider
            = await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        using IDisposable _ = Authenticate(scope.ServiceProvider);

        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRoleManager roleManager = scope.ServiceProvider.GetRequiredService<IAuthRoleManager>();
        IAuthRightManager rightManager = scope.ServiceProvider.GetRequiredService<IAuthRightManager>();
        IAuthRoleRoleRightServicePrivate roleRoleRightService
            = scope.ServiceProvider.GetRequiredService<IAuthRoleRoleRightServicePrivate>();

        AuthRole role1;
        AuthRole role2;
        AuthRole role3;
        AuthRight right1;
        AuthRight right2;
        AuthRight right3;
        AuthRight right4;
        await using (await uow.BeginAsync())
        {
            role1 = new() { Name = nameof(role1) };
            await roleManager.CreateAsync(role1);
            role2 = new() { Name = nameof(role2) };
            await roleManager.CreateAsync(role2);
            role3 = new() { Name = nameof(role3) };
            await roleManager.CreateAsync(role3);

            right1 = (await rightManager.CreateAuthRightAsync(new() { RightName = nameof(right1) })).Value!;
            right2 = (await rightManager.CreateAuthRightAsync(new() { RightName = nameof(right2) })).Value!;
            right3 = (await rightManager.CreateAuthRightAsync(new() { RightName = nameof(right3) })).Value!;
            right4 = (await rightManager.CreateAuthRightAsync(new() { RightName = nameof(right4) })).Value!;

            await uow.CommitAsync();
        }

        // Act
        AuthRoleRight addedRoleRight1;
        AuthRoleRight addedRoleRight2;
        AuthRoleRight addedRoleRight3;
        AuthRoleRight addedRoleRight4;
        AuthRoleRoleRightDto addedRoleRoleRight1;
        AuthRoleRoleRightDto addedRoleRoleRight2;
        await using (await uow.BeginAsync())
        {
            // Add the right to the role
            addedRoleRight1 = (await rightManager.AddAuthRightToAuthRoleAsync(new(role1.Id), right1.Id)).Value!;
            addedRoleRight2 = (await rightManager.AddAuthRightToAuthRoleAsync(new(role2.Id), right2.Id)).Value!;
            addedRoleRight3 = (await rightManager.AddAuthRightToAuthRoleAsync(new(role3.Id), right3.Id)).Value!;
            addedRoleRight4 = (await rightManager.AddAuthRightToAuthRoleAsync(new(role3.Id), right4.Id)).Value!;

            await uow.CommitAsync();
        }

        // Add role to another role (service methods manage their own unit of work)
        addedRoleRoleRight1
            = (await roleRoleRightService.AddAuthRoleRoleRightAsync(new(role1.Id), new(role2.Id))).Value!;
        addedRoleRoleRight2
            = (await roleRoleRightService.AddAuthRoleRoleRightAsync(new(role2.Id), new(role3.Id))).Value!;

        // Assert
        IReadOnlyList<AuthRoleRight> rights1 = (await rightManager.GetAuthRightsByRoleIdAsync(new(role1.Id))).Value!;
        IReadOnlyList<AuthRoleRight> rights2 = (await rightManager.GetAuthRightsByRoleIdAsync(new(role2.Id))).Value!;
        IReadOnlyList<AuthRoleRight> rights3 = (await rightManager.GetAuthRightsByRoleIdAsync(new(role3.Id))).Value!;

        Assert.Equal(right1.Id, addedRoleRight1.AuthRightId);
        Assert.Equal(role1.Id, addedRoleRight1.AuthRoleId);
        Assert.Single(rights1);
        Assert.Equal(right1.Id, rights1[0].AuthRightId);
        Assert.Equal(role1.Id, rights1[0].AuthRoleId);

        Assert.Equal(right2.Id, addedRoleRight2.AuthRightId);
        Assert.Equal(role2.Id, addedRoleRight2.AuthRoleId);
        Assert.Single(rights2);
        Assert.Equal(right2.Id, rights2[0].AuthRightId);
        Assert.Equal(role2.Id, rights2[0].AuthRoleId);

        Assert.Equal(right3.Id, addedRoleRight3.AuthRightId);
        Assert.Equal(role3.Id, addedRoleRight3.AuthRoleId);
        Assert.Equal(right4.Id, addedRoleRight4.AuthRightId);
        Assert.Equal(role3.Id, addedRoleRight4.AuthRoleId);
        Assert.Equal(2, rights3.Count);

        Assert.Equal(role1.Id, addedRoleRoleRight1.ParentRoleId.Value);
        Assert.Equal(role2.Id, addedRoleRoleRight1.ChildRoleId.Value);
        Assert.Equal(role2.Id, addedRoleRoleRight2.ParentRoleId.Value);
        Assert.Equal(role3.Id, addedRoleRoleRight2.ChildRoleId.Value);

        IReadOnlyList<AuthRight>
            mappings1 = (await rightManager.GetAuthRightMappingsByRoleNameAsync(role1.Name)).Value!;
        IReadOnlyList<AuthRight>
            mappings2 = (await rightManager.GetAuthRightMappingsByRoleNameAsync(role2.Name)).Value!;
        IReadOnlyList<AuthRight>
            mappings3 = (await rightManager.GetAuthRightMappingsByRoleNameAsync(role3.Name)).Value!;

        Assert.Single(mappings1);
        Assert.Equal(2, mappings2.Count);
        Assert.Equal(4, mappings3.Count);
    }

    /// <summary>Tests that adding a role-to-role mapping that creates a loop returns an error.</summary>
    [Fact(DisplayName = "AddRightRoleToRole_ShouldReturnError_WhenLoop")]
    public async Task AddRightRoleToRole_ShouldReturnError_WhenLoop_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider
            = await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        using IDisposable _ = Authenticate(scope.ServiceProvider);

        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRoleManager roleManager = scope.ServiceProvider.GetRequiredService<IAuthRoleManager>();
        IAuthRoleRoleRightServicePrivate roleRoleRightService
            = scope.ServiceProvider.GetRequiredService<IAuthRoleRoleRightServicePrivate>();

        AuthRole role1;
        AuthRole role2;
        AuthRole role3;
        await using (await uow.BeginAsync())
        {
            role1 = new() { Name = nameof(role1) };
            await roleManager.CreateAsync(role1);
            role2 = new() { Name = nameof(role2) };
            await roleManager.CreateAsync(role2);
            role3 = new() { Name = nameof(role3) };
            await roleManager.CreateAsync(role3);

            await uow.CommitAsync();
        }

        // Act (service methods manage their own unit of work)
        Result<AuthRoleRoleRightDto, Problem> add2To1;
        Result<AuthRoleRoleRightDto, Problem> add3To2;
        Result<AuthRoleRoleRightDto, Problem> add1To3;
        add2To1 = await roleRoleRightService.AddAuthRoleRoleRightAsync(new(role1.Id), new(role2.Id));
        add3To2 = await roleRoleRightService.AddAuthRoleRoleRightAsync(new(role2.Id), new(role3.Id));
        add1To3 = await roleRoleRightService.AddAuthRoleRoleRightAsync(new(role3.Id), new(role1.Id));

        // Assert
        Assert.True(add2To1.IsSuccess);
        Assert.True(add3To2.IsSuccess);
        Assert.False(add1To3.IsSuccess);
        Assert.Equal(400, add1To3.Problem.Status);
    }

    /// <summary>
    ///     Tests that deleting an unknown inheritance pair is a not found problem instead of an unhandled exception, and
    ///     that re-adding a soft-deleted relation undeletes the very same one.
    /// </summary>
    [Fact(DisplayName = "Inheritance_UnknownDeleteNotFound_ReAddUndeletes")]
    public async Task Inheritance_UnknownDeleteNotFound_ReAddUndeletes_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider
            = await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        using IDisposable _ = Authenticate(scope.ServiceProvider);

        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRoleManager roleManager = scope.ServiceProvider.GetRequiredService<IAuthRoleManager>();
        IAuthRoleRoleRightServicePrivate roleRoleRightService
            = scope.ServiceProvider.GetRequiredService<IAuthRoleRoleRightServicePrivate>();

        AuthRole parent;
        AuthRole child;
        await using (await uow.BeginAsync())
        {
            parent = new() { Name = nameof(parent) };
            await roleManager.CreateAsync(parent);
            child = new() { Name = nameof(child) };
            await roleManager.CreateAsync(child);

            await uow.CommitAsync();
        }

        // Act + Assert: deleting an unknown pair is a not found problem.
        Result<AuthRoleRoleRightDto, Problem> unknownDelete
            = await roleRoleRightService.DeleteAuthRoleRoleRightAsync(new(parent.Id), new(child.Id));
        Assert.Equal(404, unknownDelete.Problem!.Status);

        // Act + Assert: adding persists and deleting soft-deletes the relation.
        Result<AuthRoleRoleRightDto, Problem> added
            = await roleRoleRightService.AddAuthRoleRoleRightAsync(new(parent.Id), new(child.Id));
        Assert.True(added.IsSuccess, Message(added));

        Result<AuthRoleRoleRightDto, Problem> deleted
            = await roleRoleRightService.DeleteAuthRoleRoleRightAsync(new(parent.Id), new(child.Id));
        Assert.True(deleted.IsSuccess, Message(deleted));
        Assert.Equal(parent.Id, deleted.Value.ParentRoleId.Value);

        // Act + Assert: re-adding undeletes the same relation instead of violating the unique index.
        Result<AuthRoleRoleRightDto, Problem> reAdded
            = await roleRoleRightService.AddAuthRoleRoleRightAsync(new(parent.Id), new(child.Id));
        Assert.True(reAdded.IsSuccess, Message(reAdded));
        Assert.Equal(child.Id, reAdded.Value.ChildRoleId.Value);
    }

    /// <summary>
    ///     Tests that adding an inheritance does not resurrect the rights of a removed one: the sync has to run against
    ///     the living hierarchy and not against soft-deleted relations.
    /// </summary>
    [Fact(DisplayName = "AddInheritance_AfterTheParentWasRemoved_DoesNotResurrectItsRights")]
    public async Task AddInheritance_AfterTheParentWasRemoved_DoesNotResurrectItsRights_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider
            = await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRoleManager roleManager = scope.ServiceProvider.GetRequiredService<IAuthRoleManager>();
        IAuthRightManager rightManager = scope.ServiceProvider.GetRequiredService<IAuthRightManager>();

        AuthRole parent;
        AuthRole child;
        AuthRole otherParent;
        AuthRight parentRight;
        await using (await uow.BeginAsync())
        {
            parent = new() { Name = nameof(parent) };
            await roleManager.CreateAsync(parent);
            child = new() { Name = nameof(child) };
            await roleManager.CreateAsync(child);
            otherParent = new() { Name = nameof(otherParent) };
            await roleManager.CreateAsync(otherParent);
            parentRight = (await rightManager.CreateAuthRightAsync(new() { RightName = nameof(parentRight) })).Value!;

            await uow.CommitAsync();
        }

        await using (await uow.BeginAsync())
        {
            await rightManager.AddAuthRightToAuthRoleAsync(new(parent.Id), parentRight.Id);
            await uow.CommitAsync();
        }

        // Act: the child inherits from the parent and drops it again.
        await using (await uow.BeginAsync())
        {
            Assert.True((await roleManager.AddInheritanceAsync(new(parent.Id), new(child.Id))).IsSuccess);
            await uow.CommitAsync();
        }

        await using (await uow.BeginAsync())
        {
            Assert.True((await roleManager.RemoveInheritanceAsync(new(parent.Id), new(child.Id))).IsSuccess);
            await uow.CommitAsync();
        }

        // Act: a second parent without any right takes over.
        await using (await uow.BeginAsync())
        {
            Result<AuthRoleRoleRight, Problem> inherited
                = await roleManager.AddInheritanceAsync(new(otherParent.Id), new(child.Id));
            Assert.True(inherited.IsSuccess, Message(inherited));

            await uow.CommitAsync();
        }

        // Assert: the deleted edge stays out of the effective rights.
        IReadOnlyList<AuthRight> childRights
            = (await rightManager.GetAuthRightMappingsByRoleNameAsync(child.Name)).Value!;
        Assert.DoesNotContain(
            childRights,
            right => string.Equals(right.RightName, parentRight.RightName, StringComparison.Ordinal));
    }

    private static IDisposable Authenticate(IServiceProvider serviceProvider)
    {
        IAuthenticationState authenticationState = serviceProvider.GetRequiredService<IAuthenticationState>();
        return authenticationState.Change(
            new(AbstractGlobalSetup.CreateClaimsPrincipal(new UserId(Guid.NewGuid()), new TenantId(Guid.NewGuid()))));
    }

    /// <summary>Formats the problem of a faulted result for an assertion message.</summary>
    private static string Message<T>(Result<T, Problem> result)
    {
        return result.IsFaulted
            ? $"{result.Problem.GetType().Name}: {result.Problem.Title} | {result.Problem.Detail}"
            : string.Empty;
    }
}
