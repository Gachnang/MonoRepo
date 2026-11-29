using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthTenants;
using Gachnang.Auth.AuthUsers;
using Gachnang.Core;
using Gachnang.Core.Identity;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Testcontainers;
using Gachnang.Core.Types;

namespace Gachnang.Auth.Integration.AuthUsers;

/// <summary>Contains integration tests for the user service surface.</summary>
[Collection("Auth.Database")]
public class AuthUserServiceTests
{
    /// <summary>The password used by tests that need a credential.</summary>
    private const string Password = "Password!23";

    private readonly MsSqlTestContainerFixture _db;

    /// <summary>Initializes a new instance of the <see cref="AuthUserServiceTests" /> class.</summary>
    /// <param name="db">The database fixture.</param>
    public AuthUserServiceTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>
    ///     Tests that <see cref="IAuthUserServicePrivate.ResetPasswordAsync" /> consumes the token generated before and
    ///     that an unknown email fails exactly like an invalid token.
    /// </summary>
    [Fact(DisplayName = "ResetPasswordAsync_ByEmail_ConsumesGeneratedToken")]
    public async Task ResetPasswordAsync_ByEmail_ConsumesGeneratedToken_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthUserServicePrivate>();
        IAuthUserManager userManager = scope.ServiceProvider.GetRequiredService<IAuthUserManager>();

        (AuthUser user, AuthTenant tenant) = await SeedUserInTenantAsync(scope.ServiceProvider);
        Authenticate(scope.ServiceProvider, user, tenant);
        UserId userId = new(user.Id);

        AuthUser tracked = (await userManager.GetAuthUserByIdAsync(userId))!;
        string token = await userManager.GeneratePasswordResetTokenAsync(tracked);

        // Act
        Result<bool, Problem> reset = await service.ResetPasswordAsync(
            new AuthUserPasswordResetDto { Email = user.Email!, Token = token, NewPassword = "OtherPassword!23" });

        // Assert
        Assert.True(reset.IsSuccess);
        AuthUser reloaded = (await userManager.GetAuthUserByIdAsync(userId))!;
        Assert.True(await userManager.CheckPasswordAsync(reloaded, "OtherPassword!23"));
        Assert.False(await userManager.CheckPasswordAsync(reloaded, Password));

        // Act + Assert: an invalid token and an unknown email fail the same way, so the flow cannot enumerate users.
        Result<bool, Problem> invalid = await service.ResetPasswordAsync(
            new AuthUserPasswordResetDto { Email = user.Email!, Token = "invalid", NewPassword = Password });
        Assert.True(invalid.IsFaulted);

        Result<bool, Problem> unknown = await service.ResetPasswordAsync(
            new AuthUserPasswordResetDto { Email = "unknown@example.com", Token = "invalid", NewPassword = Password });
        Assert.True(unknown.IsFaulted);
        Assert.Equal(invalid.Problem!.Title, unknown.Problem!.Title);
        Assert.Equal(invalid.Problem!.Detail, unknown.Problem!.Detail);
    }

    /// <summary>
    ///     Tests that <see cref="IAuthUserServicePrivate.ConfirmEmailAsync" /> confirms the email with a valid token and
    ///     that an invalid token stays a problem.
    /// </summary>
    [Fact(DisplayName = "ConfirmEmailAsync_WithValidToken_ConfirmsEmail")]
    public async Task ConfirmEmailAsync_WithValidToken_ConfirmsEmail_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthUserServicePrivate>();
        IAuthUserManager userManager = scope.ServiceProvider.GetRequiredService<IAuthUserManager>();

        (AuthUser user, AuthTenant tenant) = await SeedUserInTenantAsync(scope.ServiceProvider);
        Authenticate(scope.ServiceProvider, user, tenant);
        UserId userId = new(user.Id);

        Assert.False((await userManager.GetAuthUserByIdAsync(userId))!.EmailConfirmed);
        string token = await userManager.GenerateEmailConfirmationTokenAsync(
            (await userManager.GetAuthUserByIdAsync(userId))!);

        // Act + Assert: an invalid token stays a problem and confirms nothing.
        Result<AuthUserDto, Problem> invalid = await service.ConfirmEmailAsync(userId, "invalid");
        Assert.True(invalid.IsFaulted);
        Assert.False((await userManager.GetAuthUserByIdAsync(userId))!.EmailConfirmed);

        // Act
        Result<AuthUserDto, Problem> confirmed = await service.ConfirmEmailAsync(userId, token);

        // Assert
        Assert.True(confirmed.IsSuccess, Message(confirmed));
        Assert.True(confirmed.Value!.EmailConfirmed);
    }

    /// <summary>
    ///     Tests that the lockout surface enables the lockout and that resetting it clears both the lockout end and the
    ///     count of failed accesses.
    /// </summary>
    [Fact(DisplayName = "Lockout_SetEnabledAndReset_ClearsLockoutAndFailedAccessCount")]
    public async Task Lockout_SetEnabledAndReset_ClearsLockoutAndFailedAccessCount_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthUserServicePrivate>();
        IAuthUserManager userManager = scope.ServiceProvider.GetRequiredService<IAuthUserManager>();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();

        (AuthUser user, AuthTenant tenant) = await SeedUserInTenantAsync(scope.ServiceProvider);
        Authenticate(scope.ServiceProvider, user, tenant);
        UserId userId = new(user.Id);

        // Act + Assert: enabling the lockout.
        Result<AuthUserDto, Problem> enabled = await service.SetLockoutEnabledAsync(userId, true);
        Assert.True(enabled.IsSuccess, Message(enabled));
        Assert.True(enabled.Value!.LockoutEnabled);

        AuthUser tracked = (await userManager.GetAuthUserByIdAsync(userId))!;
        await using (await uow.BeginAsync())
        {
            await userManager.SetLockoutEndDateAsync(tracked, DateTimeOffset.UtcNow.AddMinutes(5));
            for (int i = 0; i < 3; i++)
            {
                await userManager.AccessFailedAsync(tracked);
            }

            await uow.CommitAsync();
        }

        Assert.True(await userManager.IsLockedOutAsync(tracked));

        // Act
        Result<AuthUserDto, Problem> reset = await service.ResetLockoutAsync(userId);

        // Assert
        Assert.True(reset.IsSuccess, Message(reset));
        Assert.Null(reset.Value!.LockoutEnd);
        AuthUser reloaded = (await userManager.GetAuthUserByIdAsync(userId))!;
        Assert.False(await userManager.IsLockedOutAsync(reloaded));
        Assert.Equal(0, await userManager.GetAccessFailedCountAsync(reloaded));
    }

    /// <summary>
    ///     Tests that a successful password reset over a token also clears an active lockout and the failed access count,
    ///     so the fresh password is immediately usable.
    /// </summary>
    [Fact(DisplayName = "ResetPassword_WhileLockedOut_ClearsLockoutAndCount")]
    public async Task ResetPassword_WhileLockedOut_ClearsLockoutAndCount_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthUserServicePrivate>();
        IAuthUserManager userManager = scope.ServiceProvider.GetRequiredService<IAuthUserManager>();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();

        (AuthUser user, AuthTenant tenant) = await SeedUserInTenantAsync(scope.ServiceProvider);
        Authenticate(scope.ServiceProvider, user, tenant);
        UserId userId = new(user.Id);

        Assert.True((await service.SetLockoutEnabledAsync(userId, true)).IsSuccess);
        AuthUser tracked = (await userManager.GetAuthUserByIdAsync(userId))!;
        await using (await uow.BeginAsync())
        {
            await userManager.SetLockoutEndDateAsync(tracked, DateTimeOffset.UtcNow.AddMinutes(5));
            for (int i = 0; i < 3; i++)
            {
                await userManager.AccessFailedAsync(tracked);
            }

            await uow.CommitAsync();
        }

        Assert.True(await userManager.IsLockedOutAsync(tracked));
        string token = await userManager.GeneratePasswordResetTokenAsync(tracked);

        // Act
        Result<bool, Problem> reset = await service.ResetPasswordAsync(
            new AuthUserPasswordResetDto { Email = user.Email!, Token = token, NewPassword = "OtherPassword!23" });

        // Assert
        Assert.True(reset.IsSuccess, Message(reset));
        AuthUser reloaded = (await userManager.GetAuthUserByIdAsync(userId))!;
        Assert.False(await userManager.IsLockedOutAsync(reloaded));
        Assert.Equal(0, await userManager.GetAccessFailedCountAsync(reloaded));
    }

    /// <summary>
    ///     Tests that creating a user through the service also creates the membership to the active tenant of the caller:
    ///     without an active tenant the creation fails, with one the new user is immediately visible through the tenant
    ///     filtered reads.
    /// </summary>
    [Fact(DisplayName = "CreateAuthUser_WithoutActiveTenantFails_WithTenantTheUserIsVisible")]
    public async Task CreateAuthUser_WithoutActiveTenantFails_WithTenantTheUserIsVisible_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthUserServicePrivate>();

        (AuthUser admin, AuthTenant tenant) = await SeedUserInTenantAsync(scope.ServiceProvider);

        // Act + Assert: without an authenticated subject there is no active tenant and the user would stay invisible.
        Result<AuthUserDto, Problem> withoutTenant =
            await service.CreateAuthUserAsync(new() { UserName = "created", Email = "created@example.com" });
        Assert.True(withoutTenant.IsFaulted);

        Authenticate(scope.ServiceProvider, admin, tenant);

        // Act
        Result<AuthUserDto, Problem> created =
            await service.CreateAuthUserAsync(new() { UserName = "created", Email = "created@example.com" });

        // Assert: the new user is immediately visible through the tenant filtered read and lists the tenant.
        Assert.True(created.IsSuccess, Message(created));
        UserId newUserId = created.Value!.Id;

        Result<AuthUserDto, Problem> read = await service.GetAuthUserByIdAsync(newUserId);
        Assert.True(read.IsSuccess, Message(read));

        Result<IReadOnlyList<AuthTenantDto>, Problem> tenants = await service.GetAuthUserTenantsAsync(newUserId);
        Assert.True(tenants.IsSuccess, Message(tenants));
        Assert.Single(tenants.Value!, t => string.Equals(t.TenantName, nameof(tenant), StringComparison.Ordinal));
    }

    /// <summary>
    ///     Tests that adding a user to a role returns the user with the role id and removing it returns the user without
    ///     it.
    /// </summary>
    [Fact(DisplayName = "AddAuthUserToRole_ReflectsRoleIds_RemoveEmpties")]
    public async Task AddAuthUserToRole_ReflectsRoleIds_RemoveEmpties_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthUserServicePrivate>();
        IAuthRoleManager roleManager = scope.ServiceProvider.GetRequiredService<IAuthRoleManager>();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();

        (AuthUser user, AuthTenant tenant) = await SeedUserInTenantAsync(scope.ServiceProvider);
        Authenticate(scope.ServiceProvider, user, tenant);
        UserId userId = new(user.Id);

        AuthRole role;
        await using (await uow.BeginAsync())
        {
            role = new() { Name = nameof(role) };
            IdentityResult created = await roleManager.CreateAsync(role);
            Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(e => e.Description)));

            await uow.CommitAsync();
        }

        // Act
        Result<AuthUserWithRolesDto, Problem> added = await service.AddAuthUserToRoleAsync(userId, new(role.Id));

        // Assert: the response already carries the fresh assignment.
        Assert.True(added.IsSuccess, Message(added));
        AuthRoleId addedRoleId = Assert.Single(added.Value!.RoleIds);
        Assert.Equal(role.Id, addedRoleId.Value);

        // Act
        Result<AuthUserWithRolesDto, Problem> removed = await service.RemoveAuthUserFromRoleAsync(userId, new(role.Id));

        // Assert: the response no longer carries the removed assignment.
        Assert.True(removed.IsSuccess, Message(removed));
        Assert.Empty(removed.Value!.RoleIds);
    }

    /// <summary>
    ///     Tests that the two factor surface lists the valid providers, verifies a generated token for its provider only,
    ///     and enables the two factor authentication for the user.
    /// </summary>
    [Fact(DisplayName = "TwoFactor_VerifiesTokenForProviderAndEnables")]
    public async Task TwoFactor_VerifiesTokenForProviderAndEnables_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthUserServicePrivate>();
        IAuthUserManager userManager = scope.ServiceProvider.GetRequiredService<IAuthUserManager>();

        (AuthUser user, AuthTenant tenant) = await SeedUserInTenantAsync(scope.ServiceProvider);
        Authenticate(scope.ServiceProvider, user, tenant);
        UserId userId = new(user.Id);

        // Act + Assert: without a confirmed email no provider is valid.
        Result<IReadOnlyList<string>, Problem> before = await service.GetValidTwoFactorProvidersAsync(userId);
        Assert.True(before.IsSuccess, Message(before));
        Assert.Empty(before.Value!);

        string confirmToken = await userManager.GenerateEmailConfirmationTokenAsync(
            (await userManager.GetAuthUserByIdAsync(userId))!);
        Assert.True((await service.ConfirmEmailAsync(userId, confirmToken)).IsSuccess);

        // Act
        const string provider = "Email";
        Result<IReadOnlyList<string>, Problem> providers = await service.GetValidTwoFactorProvidersAsync(userId);

        // Assert
        Assert.True(providers.IsSuccess, Message(providers));
        Assert.Contains(provider, providers.Value!, StringComparer.Ordinal);

        AuthUser tracked = (await userManager.GetAuthUserByIdAsync(userId))!;
        string token = await userManager.GenerateTwoFactorTokenAsync(tracked, provider);

        Result<bool, Problem> valid = await service.VerifyOwnTwoFactorTokenAsync(
            new AuthUserTwoFactorVerificationDto { Provider = provider, Token = token });
        Assert.True(valid.IsSuccess, Message(valid));
        Assert.True(valid.Value);

        Result<bool, Problem> invalid = await service.VerifyOwnTwoFactorTokenAsync(
            new AuthUserTwoFactorVerificationDto { Provider = provider, Token = "invalid" });
        Assert.True(invalid.IsSuccess);
        Assert.False(invalid.Value);

        // Act + Assert: enabling the two factor authentication.
        Result<AuthUserDto, Problem> enabled = await service.SetTwoFactorEnabledAsync(userId, true);
        Assert.True(enabled.IsSuccess, Message(enabled));
        AuthUser reloaded = (await userManager.GetAuthUserByIdAsync(userId))!;
        Assert.True(await userManager.GetTwoFactorEnabledAsync(reloaded));
    }

    /// <summary>
    ///     Tests that a user can be added to and removed from a tenant, that the memberships are listed, and that a role
    ///     assigned within a tenant is only visible while the assignment exists.
    /// </summary>
    [Fact(DisplayName = "Tenant_MembershipAndScopedRole_AreExposedForCurrentUser")]
    public async Task Tenant_MembershipAndScopedRole_AreExposedForCurrentUser_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthUserServicePrivate>();
        IAuthRoleManager roleManager = scope.ServiceProvider.GetRequiredService<IAuthRoleManager>();
        IAuthTenantManager tenantManager = scope.ServiceProvider.GetRequiredService<IAuthTenantManager>();
        IAuthenticationState authenticationState = scope.ServiceProvider.GetRequiredService<IAuthenticationState>();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();

        (AuthUser user, AuthTenant first) = await SeedUserInTenantAsync(scope.ServiceProvider);
        Authenticate(scope.ServiceProvider, user, first);
        UserId userId = new(user.Id);

        AuthRole role;
        AuthTenant second;
        await using (await uow.BeginAsync())
        {
            role = new() { Name = nameof(role) };
            IdentityResult created = await roleManager.CreateAsync(role);
            Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(e => e.Description)));

            second = await tenantManager.CreateTenantAsync(new() { TenantName = nameof(second) });

            await uow.CommitAsync();
        }

        // Act + Assert: the tenant of the user is listed.
        Result<IReadOnlyList<AuthTenantDto>, Problem> tenants = await service.GetAuthUserTenantsAsync(userId);
        Assert.True(tenants.IsSuccess, Message(tenants));
        Assert.Single(tenants.Value!);
        Assert.Equal(first.TenantName, tenants.Value![0].TenantName);

        // Act + Assert: the tenant scoped role is only visible while it is assigned.
        Result<AuthUserDto, Problem> roleAdded =
            await service.AddAuthRoleToAuthUserInTenantAsync(userId, first.Id, new(role.Id));
        Assert.True(roleAdded.IsSuccess, Message(roleAdded));

        Result<IReadOnlyList<AuthRoleDto>, Problem> roles = await service.GetCurrentUserRolesAsync();
        Assert.True(roles.IsSuccess, Message(roles));
        Assert.Single(roles.Value!);
        Assert.Equal(role.Name, roles.Value![0].Name);

        Result<AuthUserDto, Problem> roleRemoved =
            await service.RemoveAuthRoleFromAuthUserInTenantAsync(userId, first.Id, new(role.Id));
        Assert.True(roleRemoved.IsSuccess, Message(roleRemoved));
        Assert.Empty((await service.GetCurrentUserRolesAsync()).Value!);

        // Act + Assert: the user is added to a second tenant and is visible there too.
        Result<AuthUserDto, Problem> added = await service.AddAuthUserToTenantAsync(userId, second.Id);
        Assert.True(added.IsSuccess, Message(added));

        authenticationState.Change(new(AbstractGlobalSetup.CreateClaimsPrincipal(userId, second.Id)));
        Result<IReadOnlyList<AuthTenantDto>, Problem> both = await service.GetAuthUserTenantsAsync(userId);
        Assert.True(both.IsSuccess, Message(both));
        Assert.Equal(2, both.Value!.Count);
        Assert.Contains(both.Value!, t => string.Equals(t.TenantName, nameof(second), StringComparison.Ordinal));

        // Act + Assert: removing the membership leaves the user without a visible tenant.
        Result<AuthUserDto, Problem> removed = await service.RemoveAuthUserFromTenantAsync(userId, second.Id);
        Assert.True(removed.IsSuccess, Message(removed));
        Assert.Equal(404, (await service.GetAuthUserByIdAsync(userId)).Problem!.Status);
    }

    /// <summary>
    ///     Tests that <see cref="IAuthUserServicePrivate.SetUserClaimAsync" /> adds a claim, replaces the value of an
    ///     existing claim of the same type, and that <see cref="IAuthUserServicePrivate.RemoveUserClaimAsync" /> removes it
    ///     again.
    /// </summary>
    [Fact(DisplayName = "SetUserClaim_AddsAndReplacesByType_RemoveUserClaimRemoves")]
    public async Task SetUserClaim_AddsAndReplacesByType_RemoveUserClaimRemoves_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthUserServicePrivate>();
        IAuthUserManager userManager = scope.ServiceProvider.GetRequiredService<IAuthUserManager>();

        (AuthUser user, AuthTenant tenant) = await SeedUserInTenantAsync(scope.ServiceProvider);
        Authenticate(scope.ServiceProvider, user, tenant);
        UserId userId = new(user.Id);
        AuthUser tracked = (await userManager.GetAuthUserByIdAsync(userId))!;

        // Act + Assert: adding a claim.
        Result<AuthUserDto, Problem> added = await service.SetUserClaimAsync(
            userId,
            new() { Type = "scope", Value = "one" });
        Assert.True(added.IsSuccess, Message(added));
        Assert.Contains(await userManager.GetClaimsAsync(tracked), c => c is { Type: "scope", Value: "one" });

        // Act + Assert: setting the same type replaces it instead of adding a second claim.
        Assert.True((await service.SetUserClaimAsync(userId, new() { Type = "scope", Value = "two" })).IsSuccess);
        IList<Claim> claims = await userManager.GetClaimsAsync(tracked);
        Assert.Single(claims, c => string.Equals(c.Type, "scope", StringComparison.Ordinal));
        Assert.Contains(claims, c => c is { Type: "scope", Value: "two" });

        // Act
        Result<AuthUserDto, Problem> removed = await service.RemoveUserClaimAsync(
            userId,
            new() { Type = "scope", Value = "two" });

        // Assert
        Assert.True(removed.IsSuccess, Message(removed));
        Assert.DoesNotContain(
            await userManager.GetClaimsAsync(tracked),
            c => string.Equals(c.Type, "scope", StringComparison.Ordinal));
    }

    /// <summary>
    ///     Tests that the public surface works on the current user only: without an authenticated subject it stays
    ///     unauthorized, and the own password can only be changed with the current one.
    /// </summary>
    [Fact(DisplayName = "GetCurrentUser_WithoutSubject_Unauthorized_AndChangeOwnPasswordRequiresCurrent")]
    public async Task GetCurrentUser_WithoutSubject_Unauthorized_AndChangeOwnPasswordRequiresCurrent_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserServicePublic service = scope.ServiceProvider.GetRequiredService<IAuthUserServicePublic>();
        IAuthUserManager userManager = scope.ServiceProvider.GetRequiredService<IAuthUserManager>();

        // Act + Assert: no subject at all.
        Result<AuthUserDto, Problem> anonymous = await service.GetCurrentUserAsync();
        Assert.Equal(401, anonymous.Problem!.Status);

        (AuthUser user, AuthTenant tenant) = await SeedUserInTenantAsync(scope.ServiceProvider);
        Authenticate(scope.ServiceProvider, user, tenant);
        UserId userId = new(user.Id);

        // Act + Assert: the current user is resolved from the subject.
        Result<AuthUserDto, Problem> current = await service.GetCurrentUserAsync();
        Assert.True(current.IsSuccess, Message(current));
        Assert.Equal(userId, current.Value!.Id);

        Result<IReadOnlyList<AuthRoleDto>, Problem> roles = await service.GetCurrentUserRolesAsync();
        Assert.True(roles.IsSuccess, Message(roles));
        Assert.Empty(roles.Value!);

        // Act + Assert: the wrong current password is a problem, the right one changes it.
        Result<bool, Problem> wrong = await service.ChangeOwnPasswordAsync(
            new AuthUserPasswordChangeDto { CurrentPassword = "WrongPassword!23", NewPassword = "OtherPassword!23" });
        Assert.True(wrong.IsFaulted);

        Result<bool, Problem> changed = await service.ChangeOwnPasswordAsync(
            new AuthUserPasswordChangeDto { CurrentPassword = Password, NewPassword = "OtherPassword!23" });
        Assert.True(changed.IsSuccess, Message(changed));
        AuthUser reloaded = (await userManager.GetAuthUserByIdAsync(userId))!;
        Assert.True(await userManager.CheckPasswordAsync(reloaded, "OtherPassword!23"));
    }

    /// <summary>Tests that a denied right shortens the private user surface before anything is loaded.</summary>
    [Fact(DisplayName = "PrivateSurface_WithoutRight_ReturnsForbidden")]
    public async Task PrivateSurface_WithoutRight_ReturnsForbidden_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetUniqueConnectionString(),
            sc => sc.AddScoped<IAuthorisation>(_ => new DenyAllAuthorisation()));
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthUserServicePrivate>();
        UserId unknownUserId = new(Guid.NewGuid());

        // Act
        Result<AuthUserDto, Problem> user = await service.GetAuthUserByIdAsync(unknownUserId);
        Result<AuthUserDto, Problem> lockout = await service.SetLockoutEnabledAsync(unknownUserId, true);

        // Assert
        Assert.Equal(403, user.Problem!.Status);
        Assert.Equal(403, lockout.Problem!.Status);
    }

    /// <summary>
    ///     Tests that the token based flows still find a user that belongs to no tenant while the caller stays anonymous,
    ///     although the very same user stays unreachable through every tenant filtered read.
    /// </summary>
    [Fact(DisplayName = "TokenFlows_FindUserThatTheTenantFilterWouldHide")]
    public async Task TokenFlows_FindUserThatTheTenantFilterWouldHide_Async()
    {
        // Arrange: a user without any tenant membership and an anonymous caller.
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthUserServicePrivate>();

        (AuthUser user, string confirmToken, string resetToken) =
            await SeedTenantlessUserWithTokensAsync(scope.ServiceProvider);
        UserId userId = new(user.Id);

        // Act + Assert: the tenant filtered read does not see the user.
        Assert.Equal(404, (await service.GetAuthUserByIdAsync(userId)).Problem!.Status);

        // Act + Assert: the email confirmation token still finds its owner and confirms it.
        Result<AuthUserDto, Problem> confirmed = await service.ConfirmEmailAsync(userId, confirmToken);
        Assert.True(confirmed.IsSuccess, Message(confirmed));
        Assert.True(confirmed.Value!.EmailConfirmed);

        // Act + Assert: so does the password reset token.
        Result<bool, Problem> reset = await service.ResetPasswordAsync(
            new AuthUserPasswordResetDto { Email = user.Email!, Token = resetToken, NewPassword = "OtherPassword!23" });
        Assert.True(reset.IsSuccess, Message(reset));
    }

    /// <summary>
    ///     Tests that both send methods require no right and no authentication: an anonymous caller with every right
    ///     denied still reaches the mail delivery for a user that belongs to a tenant its claims never name.
    /// </summary>
    [Fact(DisplayName = "SendTokenMethods_WithoutRightAndAnonymous_ReachesMailDelivery")]
    public async Task SendTokenMethods_WithoutRightAndAnonymous_ReachesMailDelivery_Async()
    {
        // Arrange: every right check is denied and the caller stays anonymous.
        await using ServiceProvider serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetUniqueConnectionString(),
            sc => sc.AddScoped<IAuthorisation>(_ => new DenyAllAuthorisation()));
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthUserServicePrivate>();

        (AuthUser user, AuthTenant _) = await SeedUserInTenantAsync(scope.ServiceProvider);
        UserId userId = new(user.Id);

        // Act + Assert: no right shortens the flow, only the missing mail delivery does; the tenant filter must not hide the user.
        Result<bool, Problem> reset = await service.SendPasswordResetTokenAsync(userId);
        Assert.True(reset.IsFaulted);
        Assert.Equal("Could not send the password reset token", reset.Problem!.Title);
        Assert.Equal("The mail delivery is not implemented yet.", reset.Problem.Detail);

        // Act + Assert: the same for the email confirmation token.
        Result<bool, Problem> confirm = await service.SendEmailConfirmationTokenAsync(userId);
        Assert.True(confirm.IsFaulted);
        Assert.Equal("Could not send the email confirmation token", confirm.Problem!.Title);
        Assert.Equal("The mail delivery is not implemented yet.", confirm.Problem.Detail);
    }

    /// <summary>
    ///     Tests that the update surface changes what it may change and never the email address or its confirmation: the
    ///     e-mail stays set at creation and only ever gets confirmed by the logged in user itself with a token.
    /// </summary>
    [Fact(DisplayName = "UpdateAuthUser_ChangesUserNameAndLockout_ButNeverEmail")]
    public async Task UpdateAuthUser_ChangesUserNameAndLockout_ButNeverEmail_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthUserServicePrivate>();
        IAuthUserManager userManager = scope.ServiceProvider.GetRequiredService<IAuthUserManager>();

        (AuthUser user, AuthTenant tenant) = await SeedUserInTenantAsync(scope.ServiceProvider);
        Authenticate(scope.ServiceProvider, user, tenant);
        UserId userId = new(user.Id);
        AuthUser tracked = (await userManager.GetAuthUserByIdAsync(userId))!;

        // Act: the update surface carries no email at all.
        Result<AuthUserDto, Problem> updated = await service.UpdateAuthUserAsync(
            userId,
            new()
            {
                UserName = "renamed",
                PhoneNumber = "+41 79 000 00 00",
                PhoneNumberConfirmed = true,
                LockoutEnabled = true,
                ConcurrencyToken = tracked.ConcurrencyToken
            });

        // Assert
        Assert.True(updated.IsSuccess, Message(updated));
        AuthUser reloaded = (await userManager.GetAuthUserByIdAsync(userId))!;
        Assert.Equal("renamed", reloaded.UserName);
        Assert.Equal(user.Email, reloaded.Email);
        Assert.False(reloaded.EmailConfirmed);
        Assert.True(reloaded.PhoneNumberConfirmed);
        Assert.True(reloaded.LockoutEnabled);
    }

    /// <summary>
    ///     Tests that the uniqueness lookups still see a user hidden behind the tenant and soft delete filters: both
    ///     indexes are globally unique and not filtered, so its name and email stay taken.
    /// </summary>
    [Fact(DisplayName = "ExistsAuthUser_InvisibleUser_StillReportsTaken")]
    public async Task ExistsAuthUser_InvisibleUser_StillReportsTaken_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthUserServicePrivate>();
        IAuthUserManager userManager = scope.ServiceProvider.GetRequiredService<IAuthUserManager>();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();

        (AuthUser user, AuthTenant tenant) = await SeedUserInTenantAsync(scope.ServiceProvider);
        Authenticate(scope.ServiceProvider, user, tenant);

        const string ghostName = "ghost";
        const string ghostEmail = "ghost@example.com";
        AuthUser ghost = new()
        {
            Id = Guid.NewGuid(),
            UserName = ghostName,
            NormalizedUserName = ghostName.ToUpperInvariant(),
            Email = ghostEmail,
            NormalizedEmail = userManager.NormalizeEmail(ghostEmail)!
        };

        await using (await uow.BeginAsync())
        {
            IdentityResult created = await userManager.CreateAsync(ghost, Password);
            Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(e => e.Description)));

            await uow.CommitAsync();
        }

        // the user is persisted before it gets deleted, otherwise the insert would never reach the database.
        await using (await uow.BeginAsync())
        {
            IdentityResult deleted = await userManager.DeleteAsync(ghost);
            Assert.True(deleted.Succeeded, string.Join("; ", deleted.Errors.Select(e => e.Description)));

            await uow.CommitAsync();
        }

        // Act + Assert: the user stays invisible through the filtered reads ...
        Assert.Equal(404, (await service.GetAuthUserByIdAsync(new(ghost.Id))).Problem!.Status);

        // ... but its name and email stay taken because both indexes are globally unique and not filtered.
        Result<bool, Problem> nameTaken = await service.ExistsAuthUserWithNameAsync(ghostName);
        Assert.True(nameTaken.IsSuccess, Message(nameTaken));
        Assert.True(nameTaken.Value);

        Result<bool, Problem> emailTaken = await service.ExistsAuthUserWithEmailAsync(ghostEmail);
        Assert.True(emailTaken.IsSuccess, Message(emailTaken));
        Assert.True(emailTaken.Value);
    }

    /// <summary>
    ///     Tests that managing the membership of a foreign tenant needs the right to update tenants: the member
    ///     administration right alone must not reach into another tenant.
    /// </summary>
    [Fact(DisplayName = "AddAuthUserToTenant_ForeignTenant_WithoutTenantUpdateRightFails")]
    public async Task AddAuthUserToTenant_ForeignTenant_WithoutTenantUpdateRightFails_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetUniqueConnectionString(),
            static sc =>
                sc.AddScoped<IAuthorisation>(_ => new DenyRightAuthorisation(AuthRightsPrivate.AuthTenants.Update)));
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthUserServicePrivate>();
        IAuthTenantManager tenantManager = scope.ServiceProvider.GetRequiredService<IAuthTenantManager>();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();

        (AuthUser user, AuthTenant own) = await SeedUserInTenantAsync(scope.ServiceProvider);
        Authenticate(scope.ServiceProvider, user, own);
        UserId userId = new(user.Id);

        AuthTenant foreign;
        await using (await uow.BeginAsync())
        {
            foreign = await tenantManager.CreateTenantAsync(new() { TenantName = nameof(foreign) });
            await uow.CommitAsync();
        }

        // Act
        Result<AuthUserDto, Problem> added = await service.AddAuthUserToTenantAsync(userId, foreign.Id);

        // Assert: the membership was refused and the user still belongs to its own tenant only.
        Assert.True(added.IsFaulted, "Expected adding the user to a foreign tenant to be denied.");
        Result<IReadOnlyList<AuthTenantDto>, Problem> tenants = await service.GetAuthUserTenantsAsync(userId);
        Assert.True(tenants.IsSuccess, Message(tenants));
        Assert.Single(tenants.Value!);
        Assert.Equal(own.TenantName, tenants.Value![0].TenantName);
    }

    /// <summary>Creates a tenant and a user that is member of it and authenticates as the user.</summary>
    private static async Task<(AuthUser User, AuthTenant Tenant)> SeedUserInTenantAsync(
        IServiceProvider serviceProvider)
    {
        IAuthUnitOfWork uow = serviceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthUserManager userManager = serviceProvider.GetRequiredService<IAuthUserManager>();
        IAuthTenantManager tenantManager = serviceProvider.GetRequiredService<IAuthTenantManager>();

        AuthUser user;
        AuthTenant tenant;
        string email = $"{nameof(user)}@example.com";
        await using (await uow.BeginAsync())
        {
            tenant = await tenantManager.CreateTenantAsync(new() { TenantName = nameof(tenant) });
            await uow.CommitAsync();
        }

        await using (await uow.BeginAsync())
        {
            user = new()
            {
                Id = Guid.NewGuid(),
                UserName = nameof(user),
                NormalizedUserName = nameof(user).ToUpperInvariant(),
                Email = email,
                NormalizedEmail = userManager.NormalizeEmail(email)!
            };

            IdentityResult created = await userManager.CreateAsync(user, Password);
            Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(e => e.Description)));

            await userManager.AddUserToTenantAsync(user, tenant);

            await uow.CommitAsync();
        }

        return (user, tenant);
    }

    /// <summary>
    ///     Seeds a user without any tenant together with its email confirmation and password reset token. The tenant
    ///     filter is only disabled inside of this method, so the caller still runs with an enabled filter.
    /// </summary>
    private static async Task<(AuthUser User, string ConfirmToken, string ResetToken)>
        SeedTenantlessUserWithTokensAsync(IServiceProvider serviceProvider)
    {
        IAuthUnitOfWork uow = serviceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthUserManager userManager = serviceProvider.GetRequiredService<IAuthUserManager>();

        using IDisposable _ = uow.DatabaseFilters.OwnedByTenant.Disable();

        string email = $"{nameof(SeedTenantlessUserWithTokensAsync)}@example.com";
        AuthUser user;
        await using (await uow.BeginAsync())
        {
            user = new()
            {
                Id = Guid.NewGuid(),
                UserName = Guid.NewGuid().ToString("N"),
                Email = email,
                NormalizedEmail = userManager.NormalizeEmail(email)!
            };

            IdentityResult created = await userManager.CreateAsync(user, Password);
            Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(e => e.Description)));

            await uow.CommitAsync();
        }

        return (user, await userManager.GenerateEmailConfirmationTokenAsync(user),
            await userManager.GeneratePasswordResetTokenAsync(user));
    }

    /// <summary>Tests that the paged user read carries each users own roles, also when it loads them in one batch.</summary>
    [Fact(DisplayName = "GetAuthUserWithRoles_Paged_ReturnsEachUsersOwnRoles")]
    public async Task GetAuthUserWithRoles_Paged_ReturnsEachUsersOwnRoles_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthUserServicePrivate>();
        IAuthUserManager userManager = scope.ServiceProvider.GetRequiredService<IAuthUserManager>();
        IAuthRoleManager roleManager = scope.ServiceProvider.GetRequiredService<IAuthRoleManager>();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();

        (AuthUser user, AuthTenant tenant) = await SeedUserInTenantAsync(scope.ServiceProvider);
        Authenticate(scope.ServiceProvider, user, tenant);

        // Act + Assert: a user without any role is read with an empty one.
        Result<PagedResult<AuthUserWithRolesDto>, Problem> beforeAssignment =
            await service.GetAuthUserWithRolesAsync(new());
        Assert.True(beforeAssignment.IsSuccess, Message(beforeAssignment));
        Assert.Empty(Assert.Single(beforeAssignment.Value!.Data).RoleIds);

        AuthRole role;
        await using (await uow.BeginAsync())
        {
            role = new() { Name = nameof(role) };
            IdentityResult created = await roleManager.CreateAsync(role);
            Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(e => e.Description)));

            await uow.CommitAsync();
        }

        await using (await uow.BeginAsync())
        {
            await userManager.AddAuthUserToRoleAsync(new(user.Id), new(role.Id));
            await uow.CommitAsync();
        }

        // Act
        Result<PagedResult<AuthUserWithRolesDto>, Problem> page = await service.GetAuthUserWithRolesAsync(new());

        // Assert
        Assert.True(page.IsSuccess, Message(page));
        AuthUserWithRolesDto dto = Assert.Single(page.Value!.Data);
        Assert.Equal(user.Id, dto.Id.Value);
        Assert.Equal(role.Id, Assert.Single(dto.RoleIds).Value);

        // Act: deleting the role leaves its membership rows behind, the read must not trip over them
        await using (await uow.BeginAsync())
        {
            await uow.AuthRoles.RemoveAsync(role);
            await uow.CommitAsync();
        }

        Result<PagedResult<AuthUserWithRolesDto>, Problem> afterRoleDeleted =
            await service.GetAuthUserWithRolesAsync(new());

        // Assert
        Assert.True(afterRoleDeleted.IsSuccess, Message(afterRoleDeleted));
        AuthUserWithRolesDto deletedRoleDto = Assert.Single(afterRoleDeleted.Value!.Data);
        Assert.Equal(user.Id, deletedRoleDto.Id.Value);
        Assert.Empty(deletedRoleDto.RoleIds);
    }

    /// <summary>
    ///     Tests that granting a global role needs the role right on top of the member administration one, so a plain
    ///     member administrator cannot elevate anyone.
    /// </summary>
    [Fact(DisplayName = "AddAuthUserToRole_WithoutRoleGrantRight_ReturnsForbidden")]
    public async Task AddAuthUserToRole_WithoutRoleGrantRight_ReturnsForbidden_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetUniqueConnectionString(),
            sc => sc.AddScoped<IAuthorisation>(_ =>
                new DenyRightAuthorisation(AuthRightsPrivate.AuthRoleRights.Create)));
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthUserServicePrivate>();
        (AuthUser user, AuthTenant tenant) = await SeedUserInTenantAsync(scope.ServiceProvider);
        Authenticate(scope.ServiceProvider, user, tenant);

        // Act
        Result<AuthUserWithRolesDto, Problem> added = await service.AddAuthUserToRoleAsync(
            new(user.Id),
            new(Guid.NewGuid()));

        // Assert
        Assert.Equal(403, added.Problem!.Status);
    }

    /// <summary>
    ///     Tests that disabling the own second factor has to be proven with the current password, while enabling it stays
    ///     free.
    /// </summary>
    [Fact(DisplayName = "SetOwnTwoFactorEnabled_DisableWithoutPassword_ReturnsValidationProblem")]
    public async Task SetOwnTwoFactorEnabled_DisableWithoutPassword_ReturnsValidationProblem_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthUserServicePrivate>();
        (AuthUser user, AuthTenant tenant) = await SeedUserInTenantAsync(scope.ServiceProvider);
        Authenticate(scope.ServiceProvider, user, tenant);

        // Act + Assert: enabling a second factor needs no proof.
        Result<AuthUserDto, Problem> enabled = await service.SetOwnTwoFactorEnabledAsync(new() { Enabled = true });
        Assert.True(enabled.IsSuccess, Message(enabled));

        // Act + Assert: dropping it without the password, or with a wrong one, is refused.
        Result<AuthUserDto, Problem> withoutPassword =
            await service.SetOwnTwoFactorEnabledAsync(new() { Enabled = false, });
        Assert.Equal(400, withoutPassword.Problem!.Status);

        Result<AuthUserDto, Problem> wrongPassword =
            await service.SetOwnTwoFactorEnabledAsync(
                new() { Enabled = false, CurrentPassword = "NotThePassword!23", });
        Assert.Equal(400, wrongPassword.Problem!.Status);

        // Act: the real password disarms it.
        Result<AuthUserDto, Problem> disabled =
            await service.SetOwnTwoFactorEnabledAsync(new() { Enabled = false, CurrentPassword = Password, });

        // Assert
        Assert.True(disabled.IsSuccess, Message(disabled));
        IAuthUserManager userManager = scope.ServiceProvider.GetRequiredService<IAuthUserManager>();
        AuthUser reloaded = (await userManager.GetAuthUserByIdAsync(new(user.Id)))!;
        Assert.False(reloaded.TwoFactorEnabled);
    }

    /// <summary>Authenticates the ambient authentication state as <paramref name="user" /> within <paramref name="tenant" />.</summary>
    /// <remarks>The authentication state is an ambient async local value, so it has to be changed inside of the test itself.</remarks>
    private static void Authenticate(IServiceProvider serviceProvider, AuthUser user, AuthTenant tenant)
    {
        IAuthenticationState authenticationState = serviceProvider.GetRequiredService<IAuthenticationState>();
        authenticationState.Change(new(AbstractGlobalSetup.CreateClaimsPrincipal(new(user.Id), tenant.Id)));
    }

    /// <summary>Formats the problem of a faulted result for an assertion message.</summary>
    private static string Message<T>(Result<T, Problem> result)
    {
        return result.IsFaulted
            ? $"{result.Problem.GetType().Name}: {result.Problem.Title} | {result.Problem.Detail}"
            : string.Empty;
    }

    /// <summary>
    ///     Tests that the anonymous token flows do not reveal whether a user id exists, nor whether its email is already
    ///     confirmed: an unknown id has to be answered like a known one.
    /// </summary>
    [Fact(DisplayName = "AnonymousTokenFlows_UnknownUserId_IsIndistinguishableFromAKnownOne")]
    public async Task AnonymousTokenFlows_UnknownUserId_IsIndistinguishableFromAKnownOne_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUserServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthUserServicePrivate>();
        UserId unknownUserId = new(Guid.NewGuid());

        // Act + Assert: sending a token to an id that belongs to nobody is answered with success.
        Result<bool, Problem> reset = await service.SendPasswordResetTokenAsync(unknownUserId);
        Assert.True(reset.IsSuccess, Message(reset));

        Result<bool, Problem> confirmation = await service.SendEmailConfirmationTokenAsync(unknownUserId);
        Assert.True(confirmation.IsSuccess, Message(confirmation));

        // Act + Assert: confirming an unknown id fails exactly like an invalid token does for a known one.
        (AuthUser user, AuthTenant _) = await SeedUserInTenantAsync(scope.ServiceProvider);
        Result<AuthUserDto, Problem> invalidToken = await service.ConfirmEmailAsync(new(user.Id), "invalid");
        Result<AuthUserDto, Problem> unknownId = await service.ConfirmEmailAsync(unknownUserId, "invalid");

        Assert.True(invalidToken.IsFaulted);
        Assert.Equal(invalidToken.Problem!.Title, unknownId.Problem!.Title);
        Assert.Equal(invalidToken.Problem.Detail, unknownId.Problem.Detail);
    }

    /// <summary>Test double that denies one named right and allows every other one.</summary>
    private sealed class DenyRightAuthorisation(string deniedRight) : IAuthorisation
    {
        /// <inheritdoc />
        public ValueTask<Result<bool, Problem>> HasRightAsync(
            string rightName,
            CancellationToken cancellationToken = default)
        {
            return new(rightName != deniedRight);
        }

        /// <inheritdoc />
        public ValueTask<Result<IReadOnlySet<string>, Problem>> GetRightsAsync(
            CancellationToken cancellationToken = default)
        {
            return new(new HashSet<string>(StringComparer.Ordinal));
        }

        /// <inheritdoc />
        public ValueTask<Problem?> ValidateRightAsync(string rightName, CancellationToken cancellationToken = default)
        {
            return new(rightName == deniedRight ? new ForbiddenProblem(rightName) : null);
        }
    }

    /// <summary>Test double that denies every right check.</summary>
    private sealed class DenyAllAuthorisation : IAuthorisation
    {
        /// <inheritdoc />
        public ValueTask<Result<bool, Problem>> HasRightAsync(
            string rightName,
            CancellationToken cancellationToken = default)
        {
            return new(false);
        }

        /// <inheritdoc />
        public ValueTask<Result<IReadOnlySet<string>, Problem>> GetRightsAsync(
            CancellationToken cancellationToken = default)
        {
            return new(new HashSet<string>(StringComparer.Ordinal));
        }

        /// <inheritdoc />
        public ValueTask<Problem?> ValidateRightAsync(string rightName, CancellationToken cancellationToken = default)
        {
            return new(new ForbiddenProblem(rightName));
        }
    }
}