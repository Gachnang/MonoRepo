using System.Globalization;
using System.Security.Claims;
using Gachnang.Core.Caching;
using Gachnang.Core.Identity;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Core.Unit.Identity;

/// <summary>Tests the rights checks and caching behaviour of <see cref="AuthenticationState" />.</summary>
public class AuthenticationStateTests
{
    /// <summary>
    ///     Tests that an authenticated user's rights are fetched once and then served from the cache with the remaining
    ///     token lifetime and the Auth rights tag.
    /// </summary>
    [Fact(DisplayName = "GetRightsAsync_Authenticated_ShouldCacheRightsUntilTokenExpiry")]
    public async Task GetRightsAsync_Authenticated_ShouldCacheRightsUntilTokenExpiry_Async()
    {
        // Arrange
        DateTimeOffset now = new(
            2026,
            1,
            1,
            0,
            0,
            0,
            TimeSpan.Zero);
        Guid userId = Guid.NewGuid();
        Guid tenantId = Guid.NewGuid();
        DateTimeOffset expirationTime = now.AddMinutes(10);
        RecordingCache cache = new();
        StubCurrentUserRightsProvider provider = new(
            new HashSet<string>(["Gachnang.Test.Read"], StringComparer.OrdinalIgnoreCase));
        await using ServiceProvider serviceProvider = CreateServiceProvider(
            cache,
            provider,
            new FixedTimeProvider(now));
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        IAuthenticationState authenticationState = scope.ServiceProvider.GetRequiredService<IAuthenticationState>();
        using IDisposable _ = authenticationState.Change(
            new(CreateClaimsPrincipal(userId, tenantId, expirationTime: expirationTime)));

        // Act
        Result<IReadOnlySet<string>, Problem> first = await authenticationState.GetRightsAsync();
        Result<IReadOnlySet<string>, Problem> second = await authenticationState.GetRightsAsync();

        // Assert
        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.True(second.Value.Contains("gachnang.test.read"));
        Assert.Equal(1, provider.Calls);

        CacheWrite write = Assert.Single(cache.Writes);
        Assert.Contains(userId.ToString("D"), write.Key, StringComparison.Ordinal);
        Assert.Contains(tenantId.ToString("D"), write.Key, StringComparison.Ordinal);
        Assert.Equal(TimeSpan.FromMinutes(10), write.Options!.Expiration);
        Assert.Contains(GachnangCacheTags.AuthRights, write.Tags, StringComparer.Ordinal);
    }

    /// <summary>
    ///     Tests that a principal without an expiration claim stores rights with the default cache options and still
    ///     carries the Auth rights tag.
    /// </summary>
    [Fact(DisplayName = "GetRightsAsync_WithoutExpiration_ShouldUseDefaultCacheOptions")]
    public async Task GetRightsAsync_WithoutExpiration_ShouldUseDefaultCacheOptions_Async()
    {
        // Arrange
        RecordingCache cache = new();
        StubCurrentUserRightsProvider provider = new(
            new HashSet<string>(["Gachnang.Test.Read"], StringComparer.OrdinalIgnoreCase));
        await using ServiceProvider serviceProvider = CreateServiceProvider(
            cache,
            provider,
            new FixedTimeProvider(DateTimeOffset.UtcNow));
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        IAuthenticationState authenticationState = scope.ServiceProvider.GetRequiredService<IAuthenticationState>();
        using IDisposable _ = authenticationState.Change(new(CreateClaimsPrincipal(Guid.NewGuid())));

        // Act
        Result<IReadOnlySet<string>, Problem> result = await authenticationState.GetRightsAsync();

        // Assert
        Assert.True(result.IsSuccess);
        CacheWrite write = Assert.Single(cache.Writes);
        Assert.Null(write.Options);
        Assert.Contains(GachnangCacheTags.AuthRights, write.Tags, StringComparer.Ordinal);
    }

    /// <summary>Tests that an already expired token's rights are returned but not cached.</summary>
    [Fact(DisplayName = "GetRightsAsync_ExpiredToken_ShouldNotCache")]
    public async Task GetRightsAsync_ExpiredToken_ShouldNotCache_Async()
    {
        // Arrange
        DateTimeOffset now = new(
            2026,
            1,
            1,
            0,
            0,
            0,
            TimeSpan.Zero);
        RecordingCache cache = new();
        StubCurrentUserRightsProvider provider = new(
            new HashSet<string>(["Gachnang.Test.Read"], StringComparer.OrdinalIgnoreCase));
        await using ServiceProvider serviceProvider = CreateServiceProvider(
            cache,
            provider,
            new FixedTimeProvider(now));
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        IAuthenticationState authenticationState = scope.ServiceProvider.GetRequiredService<IAuthenticationState>();
        using IDisposable _ = authenticationState.Change(
            new(CreateClaimsPrincipal(Guid.NewGuid(), expirationTime: now.AddMinutes(-1))));

        // Act
        Result<IReadOnlySet<string>, Problem> result = await authenticationState.GetRightsAsync();

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(1, provider.Calls);
        Assert.Empty(cache.Writes);
    }

    /// <summary>Tests that a provider fault is returned and never cached.</summary>
    [Fact(DisplayName = "GetRightsAsync_ProviderFault_ShouldNotCache")]
    public async Task GetRightsAsync_ProviderFault_ShouldNotCache_Async()
    {
        // Arrange
        RecordingCache cache = new();
        StubCurrentUserRightsProvider provider = new(new Problem { Title = "Provider failure", Detail = "Failed." });
        await using ServiceProvider serviceProvider = CreateServiceProvider(
            cache,
            provider,
            new FixedTimeProvider(DateTimeOffset.UtcNow));
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        IAuthenticationState authenticationState = scope.ServiceProvider.GetRequiredService<IAuthenticationState>();
        using IDisposable _ = authenticationState.Change(new(CreateClaimsPrincipal(Guid.NewGuid())));

        // Act
        Result<IReadOnlySet<string>, Problem> result = await authenticationState.GetRightsAsync();

        // Assert
        Assert.True(result.IsFaulted);
        Assert.Equal("Provider failure", result.Problem.Title);
        Assert.Equal(1, provider.Calls);
        Assert.Empty(cache.Writes);
    }

    /// <summary>Tests that an unauthenticated caller gets UnauthorizedProblem without touching the provider or cache.</summary>
    [Fact(DisplayName = "GetRightsAsync_Unauthenticated_ShouldReturnUnauthorized")]
    public async Task GetRightsAsync_Unauthenticated_ShouldReturnUnauthorized_Async()
    {
        // Arrange
        RecordingCache cache = new();
        StubCurrentUserRightsProvider provider = new(
            new HashSet<string>(["Gachnang.Test.Read"], StringComparer.OrdinalIgnoreCase));
        await using ServiceProvider serviceProvider = CreateServiceProvider(
            cache,
            provider,
            new FixedTimeProvider(DateTimeOffset.UtcNow));
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        IAuthenticationState authenticationState = scope.ServiceProvider.GetRequiredService<IAuthenticationState>();

        // Act
        Result<IReadOnlySet<string>, Problem> result = await authenticationState.GetRightsAsync();

        // Assert
        Assert.True(result.IsFaulted);
        Assert.Equal(UnauthorizedProblem.Instance, result.Problem);
        Assert.Equal(0, provider.Calls);
        Assert.Empty(cache.Writes);
    }

    /// <summary>
    ///     Tests that the cache key separates tenants and impersonator identities, so each principal fetches its own
    ///     rights instead of reusing another principal's cached set.
    /// </summary>
    [Fact(DisplayName = "GetRightsAsync_TenantOrImpersonatorChanges_ShouldUseSeparateCacheEntries")]
    public async Task GetRightsAsync_TenantOrImpersonatorChanges_ShouldUseSeparateCacheEntries_Async()
    {
        // Arrange
        DateTimeOffset expirationTime = DateTimeOffset.UtcNow.AddMinutes(10);
        Guid userId = Guid.NewGuid();
        Guid tenantId = Guid.NewGuid();
        Guid impersonatorUserId = Guid.NewGuid();
        RecordingCache cache = new();
        StubCurrentUserRightsProvider provider = new(
            new HashSet<string>(["Gachnang.Test.Read"], StringComparer.OrdinalIgnoreCase));
        await using ServiceProvider serviceProvider = CreateServiceProvider(
            cache,
            provider,
            new FixedTimeProvider(DateTimeOffset.UtcNow));
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        IAuthenticationState authenticationState = scope.ServiceProvider.GetRequiredService<IAuthenticationState>();

        // Act
        using (authenticationState.Change(new(CreateClaimsPrincipal(userId, tenantId, expirationTime: expirationTime))))
        {
            await authenticationState.GetRightsAsync();
        }

        using (authenticationState.Change(
                   new(CreateClaimsPrincipal(userId, Guid.NewGuid(), expirationTime: expirationTime))))
        {
            await authenticationState.GetRightsAsync();
        }

        using (authenticationState.Change(
                   new(
                       CreateClaimsPrincipal(
                           userId,
                           tenantId,
                           impersonatorUserId: impersonatorUserId,
                           expirationTime: expirationTime))))
        {
            await authenticationState.GetRightsAsync();
        }

        // Assert
        Assert.Equal(3, provider.Calls);
        Assert.Equal(3, cache.Writes.Count);
        Assert.Equal(3, cache.Writes.Select(write => write.Key).Distinct(StringComparer.Ordinal).Count());
    }

    /// <summary>Tests that a missing right is refused with ForbiddenProblem.</summary>
    [Fact(DisplayName = "ValidateRightAsync_MissingRight_ShouldReturnForbidden")]
    public async Task ValidateRightAsync_MissingRight_ShouldReturnForbidden_Async()
    {
        // Arrange
        RecordingCache cache = new();
        StubCurrentUserRightsProvider provider = new(
            new HashSet<string>(["Gachnang.Test.Read"], StringComparer.OrdinalIgnoreCase));
        await using ServiceProvider serviceProvider = CreateServiceProvider(
            cache,
            provider,
            new FixedTimeProvider(DateTimeOffset.UtcNow));
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        IAuthenticationState authenticationState = scope.ServiceProvider.GetRequiredService<IAuthenticationState>();
        using IDisposable _ = authenticationState.Change(new(CreateClaimsPrincipal(Guid.NewGuid())));

        // Act
        Problem? problem = await authenticationState.ValidateRightAsync("Gachnang.Test.Write");

        // Assert
        Assert.NotNull(problem);
        Assert.IsType<ForbiddenProblem>(problem);
    }

    private static ServiceProvider CreateServiceProvider(
        ICache cache,
        ICurrentUserRightsProvider rightsProvider,
        TimeProvider timeProvider)
    {
        ServiceCollection services = new();
        services.AddGachnangCoreCommon();
        services.AddSingleton(cache);
        services.AddSingleton(rightsProvider);
        services.AddSingleton(timeProvider);
        return services.BuildServiceProvider();
    }

    private static ClaimsPrincipal CreateClaimsPrincipal(
        Guid userId,
        Guid? tenantId = null,
        Guid? impersonatorUserId = null,
        Guid? impersonatorTenantId = null,
        DateTimeOffset? expirationTime = null)
    {
        List<Claim> claims =
        [
            new(GachnangClaimTypes.UserId, userId.ToString("D", CultureInfo.InvariantCulture)),
        ];

        if (tenantId.HasValue)
        {
            claims.Add(new(GachnangClaimTypes.TenantId, tenantId.Value.ToString("D", CultureInfo.InvariantCulture)));
        }

        if (impersonatorUserId.HasValue)
        {
            claims.Add(
                new(
                    GachnangClaimTypes.ImpersonatorUserId,
                    impersonatorUserId.Value.ToString("D", CultureInfo.InvariantCulture)));
        }

        if (impersonatorTenantId.HasValue)
        {
            claims.Add(
                new(
                    GachnangClaimTypes.ImpersonatorTenantId,
                    impersonatorTenantId.Value.ToString("D", CultureInfo.InvariantCulture)));
        }

        if (expirationTime.HasValue)
        {
            claims.Add(
                new(
                    GachnangClaimTypes.ExpirationTime,
                    expirationTime.Value.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)));
        }

        return new(new ClaimsIdentity(claims));
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            return utcNow;
        }
    }

    private sealed class StubCurrentUserRightsProvider(Result<IReadOnlySet<string>, Problem> result)
        : ICurrentUserRightsProvider
    {
        public int Calls { get; private set; }

        public ValueTask<Result<IReadOnlySet<string>, Problem>> GetCurrentUserRightsAsync(
            CancellationToken cancellationToken = default)
        {
            Calls++;
            return new(result);
        }
    }

    private sealed class RecordingCache : ICache
    {
        private readonly Dictionary<string, object?> _entries = new(StringComparer.Ordinal);

        public List<CacheWrite> Writes { get; } = [];

        public ValueTask<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
        {
            return ValueTask.FromResult(_entries.ContainsKey(key));
        }

        public ValueTask<CacheTryGetResult<T>> TryGetValueAsync<T>(
            string key,
            CancellationToken cancellationToken = default)
        {
            bool exists = _entries.TryGetValue(key, out object? value);
            return ValueTask.FromResult(new CacheTryGetResult<T>(exists, value is T typed ? typed : default(T?)));
        }

        public ValueTask<T> GetOrCreateAsync<TState, T>(
            string key,
            TState state,
            Func<TState, CancellationToken, ValueTask<T>> factory,
            CacheEntryOptions? options = null,
            IEnumerable<string>? tags = null,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public ValueTask<T> GetOrCreateAsync<T>(
            string key,
            Func<CancellationToken, ValueTask<T>> factory,
            CacheEntryOptions? options = null,
            IEnumerable<string>? tags = null,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public ValueTask SetAsync<T>(
            string key,
            T value,
            CacheEntryOptions? options = null,
            IEnumerable<string>? tags = null,
            CancellationToken cancellationToken = default)
        {
            _entries[key] = value;
            Writes.Add(new(key, options, tags?.ToArray() ?? []));
            return default;
        }

        public ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default)
        {
            _entries.Remove(key);
            return default;
        }

        public ValueTask RemoveAsync(IEnumerable<string> keys, CancellationToken cancellationToken = default)
        {
            foreach (string key in keys)
            {
                _entries.Remove(key);
            }

            return default;
        }

        public ValueTask RemoveByTagAsync(IEnumerable<string> tags, CancellationToken cancellationToken = default)
        {
            return default;
        }

        public ValueTask RemoveByTagAsync(string tag, CancellationToken cancellationToken = default)
        {
            return default;
        }
    }

    private readonly record struct CacheWrite(string Key, CacheEntryOptions? Options, string[] Tags);
}
