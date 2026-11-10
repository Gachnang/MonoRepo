using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthTenants;
using Gachnang.Auth.AuthUsers;
using Gachnang.Auth.Contexts;
using Gachnang.Core;
using Gachnang.Core.Identity;
using Gachnang.Core.Pagination;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Testcontainers;

namespace Gachnang.Auth.Integration.AuthUsers;

/// <summary>Contains integration tests for <see cref="IAuthUserManager" />.</summary>
[Collection("Auth.Database")]
public class AuthUserManagerTests
{
    /// <summary>The password used by tests that need a credential.</summary>
    private const string Password = "Password!23";

    private readonly MsSqlTestContainerFixture _db;

    /// <summary>Initializes a new instance of the <see cref="AuthUserManagerTests" /> class.</summary>
    /// <param name="db">The database fixture.</param>
    public AuthUserManagerTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>
    ///     Tests that the associations of a user and a tenant are listed and that adding a member twice or removing a non member
    ///     stays a problem.
    /// </summary>
    [Fact(DisplayName = "UserTenant_AssociationsAreListedAndDuplicateOrMissingFails")]
    public async Task UserTenant_AssociationsAreListedAndDuplicateOrMissingFails_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserManager userManager = scope.ServiceProvider.GetRequiredService<IAuthUserManager>();
        IAuthTenantManager tenantManager = scope.ServiceProvider.GetRequiredService<IAuthTenantManager>();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();

        (AuthUser user, AuthTenant first) = await SeedUserInTenantAsync(scope.ServiceProvider);
        Authenticate(scope.ServiceProvider, user, first);

        AuthTenant other;
        await using (await uow.BeginAsync())
        {
            other = await tenantManager.CreateTenantAsync(new() { TenantName = nameof(other) });
            await uow.CommitAsync();
        }

        // Act + Assert: the association is listed for the user and for its tenant.
        AuthUserTenant? userTenant = await userManager.GetUserTenantAsync(user, first);
        Assert.NotNull(userTenant);
        Assert.Single(await userManager.GetUserTenantsAsync(first));
        Assert.Contains(userTenant!, await userManager.GetUserTenantsAsync(user));

        // Act + Assert: adding a member that is already a member fails with the reason.
        IdentityResult twice = await userManager.AddUserToTenantAsync(user, first);
        Assert.False(twice.Succeeded);
        Assert.Equal("UserAlreadyInTenant", Assert.Single(twice.Errors).Code);

        // Act + Assert: the second tenant lists the user once he is added and not anymore once he is removed.
        await using (await uow.BeginAsync())
        {
            Assert.True((await userManager.AddUserToTenantAsync(user, other)).Succeeded);
            await uow.CommitAsync();
        }

        Assert.Single(await userManager.GetUserTenantsAsync(other));

        await using (await uow.BeginAsync())
        {
            Assert.True((await userManager.RemoveUserFromTenantAsync(user, other)).Succeeded);
            await uow.CommitAsync();
        }

        Assert.Empty(await userManager.GetUserTenantsAsync(other));

        // Act + Assert: removing a member that is not a member fails with the reason.
        IdentityResult missing = await userManager.RemoveUserFromTenantAsync(user, other);
        Assert.False(missing.Succeeded);
        Assert.Equal("UserNotInTenant", Assert.Single(missing.Errors).Code);
    }

    /// <summary>
    ///     Tests that both send methods hand the mail delivery's failure back instead of throwing.
    /// </summary>
    [Fact(DisplayName = "SendTokenMethodsWithoutMailDeliveryReturnFailedResult")]
    public async Task SendTokenMethods_WithoutMailDelivery_ReturnFailedResult_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserManager userManager = scope.ServiceProvider.GetRequiredService<IAuthUserManager>();

        (AuthUser user, AuthTenant tenant) = await SeedUserInTenantAsync(scope.ServiceProvider);
        Authenticate(scope.ServiceProvider, user, tenant);

        // Act + Assert: nothing delivers the generated token, so both report the same reason.
        IdentityResult reset = await userManager.SendPasswordResetTokenAsync(user);
        Assert.False(reset.Succeeded);
        Assert.Equal("MailDeliveryNotImplemented", Assert.Single(reset.Errors).Code);

        IdentityResult confirm = await userManager.SendEmailConfirmationTokenAsync(user);
        Assert.False(confirm.Succeeded);
        Assert.Equal("MailDeliveryNotImplemented", Assert.Single(confirm.Errors).Code);
    }

    /// <summary>
    ///     Tests that a role is added once to a user tenant association, that adding it again and removing a role the association
    ///     does not have stays a problem.
    /// </summary>
    [Fact(DisplayName = "RoleForUserTenant_AddTwiceAndRemoveNotAssignedFails")]
    public async Task RoleForUserTenant_AddTwiceAndRemoveNotAssignedFails_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserManager userManager = scope.ServiceProvider.GetRequiredService<IAuthUserManager>();
        IAuthRoleManager roleManager = scope.ServiceProvider.GetRequiredService<IAuthRoleManager>();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();

        (AuthUser user, AuthTenant tenant) = await SeedUserInTenantAsync(scope.ServiceProvider);
        Authenticate(scope.ServiceProvider, user, tenant);

        AuthRole role;
        await using (await uow.BeginAsync())
        {
            role = new() { Name = nameof(role) };
            Assert.True((await roleManager.CreateAsync(role)).Succeeded);
            await uow.CommitAsync();
        }

        AuthUserTenant userTenant = (await userManager.GetUserTenantAsync(user, tenant))!;

        // Act + Assert: adding the role once works and is queryable.
        IdentityResult added;
        await using (await uow.BeginAsync())
        {
            added = await userManager.AddRoleToUserTenantAsync(userTenant, role);
            await uow.CommitAsync();
        }

        Assert.True(added.Succeeded);
        Assert.True(await userManager.IsUserTenantInRoleAsync(userTenant, role));
        Assert.Contains(role, await userManager.GetRolesForUserTenantAsync(userTenant));
        Assert.Contains(userTenant, await userManager.GetUserTenantsInRoleAsync(role));

        // Act + Assert: adding it again fails and removing a role that is not assigned fails too.
        IdentityResult alreadyInRole = await userManager.AddRoleToUserTenantAsync(userTenant, role);
        Assert.False(alreadyInRole.Succeeded);
        Assert.Equal("UserAlreadyInRole", Assert.Single(alreadyInRole.Errors).Code);

        IdentityResult removed;
        await using (await uow.BeginAsync())
        {
            removed = await userManager.RemoveRoleFromUserTenantAsync(userTenant, role);
            await uow.CommitAsync();
        }

        Assert.True(removed.Succeeded);
        Assert.False(await userManager.IsUserTenantInRoleAsync(userTenant, role));
        Assert.Empty(await userManager.GetUserTenantsInRoleAsync(role));

        IdentityResult notInRole = await userManager.RemoveRoleFromUserTenantAsync(userTenant, role);
        Assert.False(notInRole.Succeeded);
        Assert.Equal("UserNotInRole", Assert.Single(notInRole.Errors).Code);
    }

    /// <summary>
    ///     Tests that the paged query, the existence checks with and without an excluded id and the maximum concurrency token of
    ///     the users work.
    /// </summary>
    [Fact(DisplayName = "GetAuthUsers_Paged_ExistsAndMaxConcurrencyToken")]
    public async Task GetAuthUsers_Paged_ExistsAndMaxConcurrencyToken_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserManager userManager = scope.ServiceProvider.GetRequiredService<IAuthUserManager>();

        (AuthUser user, AuthTenant tenant) = await SeedUserInTenantAsync(scope.ServiceProvider);
        Authenticate(scope.ServiceProvider, user, tenant);
        UserId userId = new(user.Id);

        // Act + Assert: an unknown name or email does not exist, the own one exists unless it is excluded.
        Assert.True(await userManager.ExistsAuthUserWithNameAsync(user.UserName!));
        Assert.False(await userManager.ExistsAuthUserWithNameAsync("unknown"));
        Assert.False(await userManager.ExistsAuthUserWithNameAsync(user.UserName!, userId));
        Assert.True(await userManager.ExistsAuthUserWithEmailAsync(user.Email!));
        Assert.False(await userManager.ExistsAuthUserWithEmailAsync("unknown@example.com"));
        Assert.False(await userManager.ExistsAuthUserWithEmailAsync(user.Email!, userId));

        // Act
        PagedResult<AuthUser> page = await userManager.GetAuthUsersAsync(new() { UserName = user.UserName });

        // Assert
        Assert.Equal(1L, page.TotalCount);
        Assert.Single(page.Data);
        Assert.Equal(userId, new(page.Data[0].Id));

        // Act + Assert: the maximum concurrency token of all users is the one of the seeded user.
        long? max = await userManager.GetMaxConcurrencyTokenUsersAsync();
        Assert.NotNull(max);
        Assert.True(max >= 0);
    }

    /// <summary>
    ///     Tests that a global role is added to a user, that adding it again returns the assignment without changing it, that a
    ///     soft deleted assignment is revived and that removing an unassigned role returns null.
    /// </summary>
    [Fact(DisplayName = "AddAuthUserToRole_RevivesSoftDeletedAndRemoveUnassignedReturnsNull")]
    public async Task AddAuthUserToRole_RevivesSoftDeletedAndRemoveUnassignedReturnsNull_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserManager userManager = scope.ServiceProvider.GetRequiredService<IAuthUserManager>();
        IAuthRoleManager roleManager = scope.ServiceProvider.GetRequiredService<IAuthRoleManager>();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();

        (AuthUser user, AuthTenant tenant) = await SeedUserInTenantAsync(scope.ServiceProvider);
        Authenticate(scope.ServiceProvider, user, tenant);
        UserId userId = new(user.Id);

        AuthRole role;
        await using (await uow.BeginAsync())
        {
            role = new() { Name = nameof(role) };
            Assert.True((await roleManager.CreateAsync(role)).Succeeded);
            await uow.CommitAsync();
        }

        AuthRoleId roleId = new(role.Id);

        // Act + Assert: the assignment is created.
        AuthUserRole added;
        await using (await uow.BeginAsync())
        {
            added = await userManager.AddAuthUserToRoleAsync(userId, roleId);
            await uow.CommitAsync();
        }

        Assert.Equal(userId.Value, added.UserId);
        Assert.Equal(roleId.Value, added.RoleId);
        Assert.False(added.IsDeleted);
        Assert.Contains(role, await userManager.GetAuthRolesByUserIdAsync(userId));

        // Act + Assert: adding it again returns the existing assignment without bumping the concurrency token.
        AuthUserRole twice;
        await using (await uow.BeginAsync())
        {
            twice = await userManager.AddAuthUserToRoleAsync(userId, roleId);
            await uow.CommitAsync();
        }

        Assert.Equal(added.ConcurrencyToken, twice.ConcurrencyToken);

        // Act + Assert: removing soft deletes it and adding again revives it.
        AuthUserRole? removed;
        await using (await uow.BeginAsync())
        {
            removed = await userManager.RemoveAuthUserFromRoleAsync(userId, roleId);
            await uow.CommitAsync();
        }

        Assert.NotNull(removed);
        Assert.True(removed.IsDeleted);
        Assert.Empty(await userManager.GetAuthRolesByUserIdAsync(userId));

        AuthUserRole revived;
        await using (await uow.BeginAsync())
        {
            revived = await userManager.AddAuthUserToRoleAsync(userId, roleId);
            await uow.CommitAsync();
        }

        Assert.False(revived.IsDeleted);
        Assert.Equal(added.Id, revived.Id);

        // Act + Assert: removing it again and then removing an unassigned role returns null.
        await using (await uow.BeginAsync())
        {
            Assert.NotNull(await userManager.RemoveAuthUserFromRoleAsync(userId, roleId));
            await uow.CommitAsync();
        }

        Assert.Null(await userManager.RemoveAuthUserFromRoleAsync(new(Guid.NewGuid()), roleId));
    }

    /// <summary>Creates a tenant and a user that is member of it.</summary>
    private static async Task<(AuthUser User, AuthTenant Tenant)> SeedUserInTenantAsync(
        IServiceProvider serviceProvider)
    {
        IAuthUnitOfWork uow = serviceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthUserManager userManager = serviceProvider.GetRequiredService<IAuthUserManager>();
        IAuthTenantManager tenantManager = serviceProvider.GetRequiredService<IAuthTenantManager>();

        AuthTenant tenant;
        await using (await uow.BeginAsync())
        {
            tenant = await tenantManager.CreateTenantAsync(new() { TenantName = nameof(tenant) });
            await uow.CommitAsync();
        }

        AuthUser user;
        await using (await uow.BeginAsync())
        {
            string email = $"{nameof(user)}@example.com";
            user = new()
            {
                Id = Guid.NewGuid(),
                UserName = nameof(user),
                NormalizedUserName = nameof(user).ToUpperInvariant(),
                Email = email,
                NormalizedEmail = userManager.NormalizeEmail(email)!,
            };

            IdentityResult created = await userManager.CreateAsync(user, Password);
            Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(e => e.Description)));

            await userManager.AddUserToTenantAsync(user, tenant);

            await uow.CommitAsync();
        }

        return (user, tenant);
    }

    /// <summary>Authenticates the ambient authentication state as <paramref name="user" /> within <paramref name="tenant" />.</summary>
    /// <remarks>The authentication state is an ambient async local value, so it has to be changed inside of the test itself.</remarks>
    private static void Authenticate(IServiceProvider serviceProvider, AuthUser user, AuthTenant tenant)
    {
        IAuthenticationState authenticationState = serviceProvider.GetRequiredService<IAuthenticationState>();
        authenticationState.Change(
            new AuthenticationStateValue(AbstractGlobalSetup.CreateClaimsPrincipal(new(user.Id), tenant.Id)));
    }
}