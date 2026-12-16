using System.Collections.Immutable;
using System.Security.Claims;
using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthUsers;
using Gachnang.Core;
using Gachnang.Core.Identity;
using Gachnang.Core.Problems;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Testcontainers;
using Gachnang.Core.Types;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Gachnang.Auth.Integration.AuthRoles;

/// <summary>Contains integration tests for the role claim surface of <see cref="IAuthRoleServicePrivate" />.</summary>
[Collection("Auth.Database")]
public class AuthRoleClaimServiceTests
{
    private readonly MsSqlTestContainerFixture _db;

    /// <summary>Initializes a new instance of the <see cref="AuthRoleClaimServiceTests" /> class.</summary>
    public AuthRoleClaimServiceTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>Tests that a claim gets added and that a second value of the same type stays next to the first one.</summary>
    [Fact(DisplayName = "AddAuthRoleClaim_ShouldStoreThePair_AndGetShouldReturnBothValues")]
    public async Task AddAuthRoleClaim_ShouldStoreThePair_AndGetShouldReturnBothValues_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider
            = await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        using IDisposable _ = Authenticate(scope.ServiceProvider);

        IAuthRoleServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthRoleServicePrivate>();
        AuthRoleId roleId = new((await SeedRoleAsync(scope.ServiceProvider)).Id);

        // Act
        Result<AuthRoleDto, Problem> first = await service.AddAuthRoleClaimAsync(
            roleId,
            new() { Type = "scope", Value = "read" });
        Result<AuthRoleDto, Problem> second = await service.AddAuthRoleClaimAsync(
            roleId,
            new() { Type = "scope", Value = "write" });

        // Assert: a role claim is keyed by the pair of type and value, so both values stay
        Assert.True(first.IsSuccess, Message(first));
        Assert.True(second.IsSuccess, Message(second));
        Result<IReadOnlyList<ClaimDto>, Problem> claims = await service.GetAuthRoleClaimsAsync(roleId);
        Assert.True(claims.IsSuccess, Message(claims));
        Assert.Equal(2, claims.Value.Count);
        Assert.Contains(
            claims.Value,
            claim => string.Equals(claim.Type, "scope", StringComparison.Ordinal) &&
                string.Equals(claim.Value, "read", StringComparison.Ordinal));
        Assert.Contains(
            claims.Value,
            claim => string.Equals(claim.Type, "scope", StringComparison.Ordinal) &&
                string.Equals(claim.Value, "write", StringComparison.Ordinal));
    }

    /// <summary>Tests that removing a claim removes only the exact pair and that an unknown pair is reported.</summary>
    [Fact(DisplayName = "RemoveAuthRoleClaim_ShouldOnlyRemoveTheExactPair")]
    public async Task RemoveAuthRoleClaim_ShouldOnlyRemoveTheExactPair_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider
            = await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        using IDisposable _ = Authenticate(scope.ServiceProvider);

        IAuthRoleServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthRoleServicePrivate>();
        AuthRoleId roleId = new((await SeedRoleAsync(scope.ServiceProvider)).Id);
        Assert.True((await service.AddAuthRoleClaimAsync(roleId, new() { Type = "scope", Value = "read" })).IsSuccess);
        Assert.True((await service.AddAuthRoleClaimAsync(roleId, new() { Type = "other", Value = "keep" })).IsSuccess);

        // Act
        Result<AuthRoleDto, Problem> removed = await service.RemoveAuthRoleClaimAsync(
            roleId,
            new() { Type = "scope", Value = "read" });
        Result<AuthRoleDto, Problem> unknown = await service.RemoveAuthRoleClaimAsync(
            roleId,
            new() { Type = "scope", Value = "unknown" });

        // Assert: the other claim stays and a pair the role does not hold is a 404 instead of a silent no-op
        Assert.True(removed.IsSuccess, Message(removed));
        Result<IReadOnlyList<ClaimDto>, Problem> claims = await service.GetAuthRoleClaimsAsync(roleId);
        Assert.True(claims.IsSuccess, Message(claims));
        ClaimDto remaining = Assert.Single(claims.Value);
        Assert.Equal("other", remaining.Type);
        Assert.Equal("keep", remaining.Value);
        Assert.Equal(404, unknown.Problem!.Status);
    }

    /// <summary>Tests that an empty claim type is rejected before anything gets stored.</summary>
    [Fact(DisplayName = "AddAuthRoleClaim_ShouldReturnValidationProblem_WhenTypeIsEmpty")]
    public async Task AddAuthRoleClaim_ShouldReturnValidationProblem_WhenTypeIsEmpty_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider
            = await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        using IDisposable _ = Authenticate(scope.ServiceProvider);

        IAuthRoleServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthRoleServicePrivate>();
        AuthRoleId roleId = new((await SeedRoleAsync(scope.ServiceProvider)).Id);

        // Act
        Result<AuthRoleDto, Problem> added = await service.AddAuthRoleClaimAsync(roleId, new() { Value = "read" });

        // Assert
        Assert.Equal(400, added.Problem!.Status);
        Assert.Equal(404, (await service.GetAuthRoleClaimsAsync(new(Guid.NewGuid()))).Problem!.Status);
    }

    /// <summary>
    ///     Tests that a role claim added through the service surface reaches the principal, and that it is routed to the
    ///     access token only: an arbitrary claim type is no <see cref="Gachnang.Core.Identity.GachnangClaimTypes" /> claim, so
    ///     it never gets the identity token destination.
    /// </summary>
    [Fact(DisplayName = "AddAuthRoleClaim_ShouldReachThePrincipal_AndOnlyTheAccessToken")]
    public async Task AddAuthRoleClaim_ShouldReachThePrincipal_AndOnlyTheAccessToken_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider
            = await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        using IDisposable _ = Authenticate(scope.ServiceProvider);

        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthUserManager userManager = scope.ServiceProvider.GetRequiredService<IAuthUserManager>();
        IAuthRoleServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthRoleServicePrivate>();
        AuthRole role = await SeedRoleAsync(scope.ServiceProvider);

        AuthUser user;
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

            await userManager.AddAuthUserToRoleAsync(new(user.Id), new(role.Id));
            await uow.CommitAsync();
        }

        // Act: the role claim is added through the service surface, then the principal gets created out of it.
        Assert.True(
            (await service.AddAuthRoleClaimAsync(new(role.Id), new() { Type = "custom_claim", Value = "custom_value" }))
            .IsSuccess);

        IAuthUserClaimsPrincipalFactory factory
            = scope.ServiceProvider.GetRequiredService<IAuthUserClaimsPrincipalFactory>();
        ClaimsPrincipal principal = await factory.CreateAsync(user);

        // Assert: the role claim is on the principal and travels into the access token, not into the identity token.
        Assert.True(principal.IsInRole(role.Name));
        Claim claim = principal.FindAll("custom_claim").Single();
        Assert.Equal("custom_value", claim.Value);
        ImmutableArray<string> destinations = claim.GetDestinations();
        Assert.Contains(destinations, d => string.Equals(d, Destinations.AccessToken, StringComparison.Ordinal));
        Assert.DoesNotContain(
            destinations,
            d => string.Equals(d, Destinations.IdentityToken, StringComparison.Ordinal));
    }

    /// <summary>Tests that the role claim surface shortens before anything is loaded when the right is missing.</summary>
    [Fact(DisplayName = "AuthRoleClaim_WithoutRight_ReturnsForbidden")]
    public async Task AuthRoleClaim_WithoutRight_ReturnsForbidden_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetUniqueConnectionString(),
            sc => sc.AddScoped<ICurrentUserRightsProvider>(_ => new DenyAllCurrentUserRightsProvider()));
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        using IDisposable _ = Authenticate(scope.ServiceProvider);
        IAuthRoleServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthRoleServicePrivate>();
        AuthRoleId roleId = new(Guid.NewGuid());

        // Act
        Result<AuthRoleDto, Problem> added = await service.AddAuthRoleClaimAsync(
            roleId,
            new() { Type = "scope", Value = "read" });
        Result<AuthRoleDto, Problem> removed = await service.RemoveAuthRoleClaimAsync(
            roleId,
            new() { Type = "scope", Value = "read" });
        Result<IReadOnlyList<ClaimDto>, Problem> claims = await service.GetAuthRoleClaimsAsync(roleId);

        // Assert
        Assert.Equal(403, added.Problem!.Status);
        Assert.Equal(403, removed.Problem!.Status);
        Assert.Equal(403, claims.Problem!.Status);
    }

    private static async Task<AuthRole> SeedRoleAsync(IServiceProvider services)
    {
        IAuthUnitOfWork uow = services.GetRequiredService<IAuthUnitOfWork>();
        IAuthRoleManager roleManager = services.GetRequiredService<IAuthRoleManager>();

        AuthRole role;
        await using (await uow.BeginAsync())
        {
            role = new() { Name = Guid.NewGuid().ToString() };
            await roleManager.CreateAsync(role);
            await uow.CommitAsync();
        }

        return role;
    }

    private static IDisposable Authenticate(IServiceProvider serviceProvider)
    {
        IAuthenticationState authenticationState = serviceProvider.GetRequiredService<IAuthenticationState>();
        return authenticationState.Change(
            new(AbstractGlobalSetup.CreateClaimsPrincipal(new UserId(Guid.NewGuid()), new TenantId(Guid.NewGuid()))));
    }

    private static string Message<T>(Result<T, Problem> result)
    {
        return result.IsFaulted
            ? $"{result.Problem.GetType().Name}: {result.Problem.Title} | {result.Problem.Detail}"
            : string.Empty;
    }

    /// <summary>Test double that denies every right check.</summary>
    private sealed class DenyAllCurrentUserRightsProvider : ICurrentUserRightsProvider
    {
        /// <inheritdoc />
        public ValueTask<Result<IReadOnlySet<string>, Problem>> GetCurrentUserRightsAsync(
            CancellationToken cancellationToken = default)
        {
            return new(
                new Result<IReadOnlySet<string>, Problem>(new HashSet<string>(StringComparer.OrdinalIgnoreCase)));
        }
    }
}
