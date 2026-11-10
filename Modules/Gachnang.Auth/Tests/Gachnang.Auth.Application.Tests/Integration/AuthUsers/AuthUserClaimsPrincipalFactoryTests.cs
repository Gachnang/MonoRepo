using System.Collections.Immutable;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using OpenIddict.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Gachnang.Auth.AuthAuthorizations;
using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthTenants;
using Gachnang.Auth.AuthUsers;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Identity;
using Gachnang.Core.Problems;
using Gachnang.Core.Testcontainers;
using Gachnang.Core.Types;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Gachnang.Auth.Integration.AuthUsers;

/// <summary>Contains integration tests for <see cref="IAuthUserClaimsPrincipalFactory" />.</summary>
[Collection("Auth.Database")]
public class AuthUserClaimsPrincipalFactoryTests
{
    private readonly MsSqlTestContainerFixture _db;

    /// <summary>
    /// Initializes a new instance of the <see cref="AuthUserClaimsPrincipalFactoryTests"/> class.
    /// </summary>
    /// <param name="db">The database fixture.</param>
    public AuthUserClaimsPrincipalFactoryTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>
    ///     Tests that a role scoped to the user tenant only grants its right when the user tenant was resolved: without it
    ///     the role must not appear as a claim, with it the right is granted.
    /// </summary>
    [Fact(DisplayName = "CreateAsync_ShouldGrantTenantScopedRoleRight_OnlyWithUserTenant")]
    public async Task CreateAsync_ShouldGrantTenantScopedRoleRight_OnlyWithUserTenant_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthUserManager userManager = scope.ServiceProvider.GetRequiredService<IAuthUserManager>();
        IAuthTenantManager tenantManager = scope.ServiceProvider.GetRequiredService<IAuthTenantManager>();
        IAuthRoleManager roleManager = scope.ServiceProvider.GetRequiredService<IAuthRoleManager>();
        IAuthRightManager rightManager = scope.ServiceProvider.GetRequiredService<IAuthRightManager>();

        AuthUser user;
        AuthTenant tenant;
        AuthRole role;
        AuthRight right;
        await using (await uow.BeginAsync())
        {
            user = new()
            {
                Id = Guid.NewGuid(),
                UserName = nameof(user),
                NormalizedUserName = nameof(user).ToUpperInvariant(),
                Email = $"{nameof(user)}@example.com",
            };
            IdentityResult created = await userManager.CreateAsync(user);
            Assert.True(created.Succeeded, string.Join(", ", created.Errors.Select(e => e.Code)));
            tenant = await tenantManager.CreateTenantAsync(new() { TenantName = nameof(tenant) });

            role = new() { Name = nameof(role) };
            await roleManager.CreateAsync(role);
            right = (await rightManager.CreateAuthRightAsync(new() { RightName = nameof(right) })).Value!;

            await uow.CommitAsync();
        }

        await using (await uow.BeginAsync())
        {
            await rightManager.AddAuthRightToAuthRoleAsync(new(role.Id), right.Id);
            await userManager.AddUserToTenantAsync(user, tenant);
            await uow.CommitAsync();
        }

        AuthUserTenant userTenant = (await userManager.GetUserTenantAsync(user, tenant))!;
        await using (await uow.BeginAsync())
        {
            await userManager.AddRoleToUserTenantAsync(userTenant, role);
            await uow.CommitAsync();
        }

        IAuthUserClaimsPrincipalFactory factory =
            scope.ServiceProvider.GetRequiredService<IAuthUserClaimsPrincipalFactory>();
        IAuthenticationState authenticationState = scope.ServiceProvider.GetRequiredService<IAuthenticationState>();
        IAuthRightServicePublic rightService = scope.ServiceProvider.GetRequiredService<IAuthRightServicePublic>();

        // Act + Assert: without a resolved tenant, the tenant-scoped role must not be in the claims and grants no right.
        ClaimsPrincipal withoutTenant = await factory.CreateAsync(user, null);
        authenticationState.Change(new AuthenticationStateValue(withoutTenant));
        Assert.False(withoutTenant.IsInRole(role.Name));
        Result<IReadOnlySet<string>, Problem> emptyRights = await rightService.GetCurrentUserRightsAsync();
        Assert.True(emptyRights.IsSuccess);
        Assert.DoesNotContain(right.RightName, emptyRights.Value);

        // Act + Assert: with the resolved tenant, the role is added as claim and grants its right.
        ClaimsPrincipal principal = await factory.CreateAsync(user, null, userTenant);
        authenticationState.Change(new AuthenticationStateValue(principal));
        Assert.True(principal.IsInRole(role.Name));
        Result<IReadOnlySet<string>, Problem> rights = await rightService.GetCurrentUserRightsAsync();
        Assert.True(rights.IsSuccess);
        Assert.Contains(right.RightName, rights.Value);
    }

    /// <summary>
    ///     Tests that the single-argument <see cref="IUserClaimsPrincipalFactory{AuthUser}.CreateAsync" /> inherited by
    ///     <see cref="IAuthUserClaimsPrincipalFactory" /> adds the user's global (public) roles as role claims together with
    ///     the role's own claims.
    /// </summary>
    [Fact(DisplayName = "CreateAsync_WithUserOnly_AddsGlobalRoleAndItsRoleClaims")]
    public async Task CreateAsync_WithUserOnly_AddsGlobalRoleAndItsRoleClaims_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthUserManager userManager = scope.ServiceProvider.GetRequiredService<IAuthUserManager>();
        IAuthRoleManager roleManager = scope.ServiceProvider.GetRequiredService<IAuthRoleManager>();

        AuthUser roleUser;
        AuthRole globalRole;
        await using (await uow.BeginAsync())
        {
            roleUser = new()
            {
                Id = Guid.NewGuid(),
                UserName = nameof(roleUser),
                NormalizedUserName = nameof(roleUser).ToUpperInvariant(),
                Email = $"{nameof(roleUser)}@example.com",
            };
            IdentityResult created = await userManager.CreateAsync(roleUser);
            Assert.True(created.Succeeded, string.Join(", ", created.Errors.Select(e => e.Code)));

            globalRole = new() { Name = nameof(globalRole) };
            IdentityResult roleCreated = await roleManager.CreateAsync(globalRole);
            Assert.True(roleCreated.Succeeded, string.Join(", ", roleCreated.Errors.Select(e => e.Code)));

            await uow.CommitAsync();
        }

        await using (await uow.BeginAsync())
        {
            IdentityResult claimAdded = await roleManager.AddClaimAsync(
                globalRole,
                new("global_claim", "global_value"));
            Assert.True(claimAdded.Succeeded, string.Join(", ", claimAdded.Errors.Select(e => e.Code)));

            await userManager.AddAuthUserToRoleAsync(new(roleUser.Id), new(globalRole.Id));
            await uow.CommitAsync();
        }

        IAuthUserClaimsPrincipalFactory factory =
            scope.ServiceProvider.GetRequiredService<IAuthUserClaimsPrincipalFactory>();

        // Act: the single-argument overload.
        ClaimsPrincipal principal = await factory.CreateAsync(roleUser);

        // Assert
        Assert.True(principal.IsInRole(globalRole.Name));
        Assert.Contains(
            principal.Claims,
            c => string.Equals(c.Type, "global_claim", StringComparison.Ordinal) &&
                 string.Equals(c.Value, "global_value", StringComparison.Ordinal));
    }

    /// <summary>
    ///     Tests that <see cref="IAuthUserClaimsPrincipalFactory.AddClaimsAsync" /> sets the authorization id and routes
    ///     claims whose mapped scope was granted to the identity-token destination, while the security stamp never gets one.
    /// </summary>
    [Fact(DisplayName = "AddClaimsAsync_WithAuthorization_SetsAuthorizationId_AndScopedClaimDestinations")]
    public async Task AddClaimsAsync_WithAuthorization_SetsAuthorizationId_AndScopedClaimDestinations_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        IAuthUserClaimsPrincipalFactory factory =
            scope.ServiceProvider.GetRequiredService<IAuthUserClaimsPrincipalFactory>();

        AuthUser user = new()
        {
            Id = Guid.NewGuid(),
            UserName = "detached",
            NormalizedUserName = "DETACHED",
            SecurityStamp = "test_stamp",
        };
        ClaimsIdentity identity = new("Identity.Application");
        identity.AddClaim(new(Claims.Private.Scope, Scopes.Profile));

        AuthAuthorization authorization = new() { Id = Guid.NewGuid() };

        // Act
        await factory.AddClaimsAsync(identity, user, authorization);

        // Assert: the authorization id became a claim.
        ClaimsPrincipal principal = new(identity);
        Assert.True(principal.HasClaim(Claims.Private.AuthorizationId, authorization.Id.ToString()));

        // The name claim maps to the granted "profile" scope, so it must also be marked for the identity token; the
        // security stamp must never be sent to the client.
        Claim nameClaim = principal.FindAll(GachnangClaimTypes.UserName).Single();
        ImmutableArray<string> nameDestinations = nameClaim.GetDestinations();
        Assert.True(nameDestinations.Contains(Destinations.AccessToken, StringComparer.OrdinalIgnoreCase));
        Assert.True(nameDestinations.Contains(Destinations.IdentityToken, StringComparer.OrdinalIgnoreCase));

        Claim stampClaim = principal.FindAll(GachnangClaimTypes.SecurityStamp).Single();
        Assert.Empty(stampClaim.GetDestinations());
    }

    /// <summary>
    ///     Tests that a user tenant which does not belong to the user is rejected before any claim is written: neither the
    ///     foreign membership nor anything else reaches the identity.
    /// </summary>
    [Fact(DisplayName = "AddClaimsAsync_WithForeignUserTenant_ThrowsBeforeWritingAnyClaim")]
    public async Task AddClaimsAsync_WithForeignUserTenant_ThrowsBeforeWritingAnyClaim_Async()
    {
        // Arrange: a subject without any membership and a membership of a different user.
        await using ServiceProvider serviceProvider =
            await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthUserManager userManager = scope.ServiceProvider.GetRequiredService<IAuthUserManager>();
        IAuthTenantManager tenantManager = scope.ServiceProvider.GetRequiredService<IAuthTenantManager>();

        AuthUser subject;
        AuthUser other;
        AuthTenant tenant;
        await using (await uow.BeginAsync())
        {
            subject = new()
            {
                Id = Guid.NewGuid(),
                UserName = nameof(subject),
                NormalizedUserName = nameof(subject).ToUpperInvariant(),
                Email = $"{nameof(subject)}@example.com",
            };
            IdentityResult subjectCreated = await userManager.CreateAsync(subject);
            Assert.True(subjectCreated.Succeeded, string.Join(", ", subjectCreated.Errors.Select(e => e.Code)));

            other = new()
            {
                Id = Guid.NewGuid(),
                UserName = nameof(other),
                NormalizedUserName = nameof(other).ToUpperInvariant(),
                Email = $"{nameof(other)}@example.com",
            };
            IdentityResult otherCreated = await userManager.CreateAsync(other);
            Assert.True(otherCreated.Succeeded, string.Join(", ", otherCreated.Errors.Select(e => e.Code)));

            tenant = await tenantManager.CreateTenantAsync(new() { TenantName = nameof(tenant) });
            await uow.CommitAsync();
        }

        await using (await uow.BeginAsync())
        {
            await userManager.AddUserToTenantAsync(other, tenant);
            await uow.CommitAsync();
        }

        AuthUserTenant foreign = (await userManager.GetUserTenantAsync(other, tenant))!;

        IAuthUserClaimsPrincipalFactory factory =
            scope.ServiceProvider.GetRequiredService<IAuthUserClaimsPrincipalFactory>();
        ClaimsIdentity identity = new("Identity.Application");

        // Act + Assert: the guard throws and nothing was written to the identity.
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            factory.AddClaimsAsync(identity, subject, userTenant: foreign).AsTask());
        Assert.Empty(identity.Claims);

        // The same rejection through the principal overload which resolves the claims internally.
        await Assert.ThrowsAsync<InvalidOperationException>(() => factory.CreateAsync(subject, null, foreign));
    }
}