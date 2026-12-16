using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Gachnang.Core.Caching;
using Gachnang.Core.Context;
using Gachnang.Core.Extensions;
using Gachnang.Core.Problems;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Types;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Core.Identity;

/// <summary>Defines the current authentication state.</summary>
[DebuggerDisplay("IsAuthenticated = {IsAuthenticated}, UserName = {UserName}, TenantName = {TenantName}")]
internal sealed class AuthenticationState : IAuthenticationState
{
    private readonly IServiceProvider _serviceProvider;

    /// <summary>Creates a new <see cref="AuthenticationState" /> object.</summary>
    public AuthenticationState(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    private ICache Cache
    {
        get
        {
            field ??= _serviceProvider.GetRequiredService<ICache>();
            return field;
        }
    }

    private ICurrentUserRightsProvider CurrentUserRightsProvider
    {
        get
        {
            field ??= _serviceProvider.GetRequiredService<ICurrentUserRightsProvider>();
            return field;
        }
    }

    private IContextValue<AuthenticationStateValue?> ContextValue
    {
        get
        {
            field ??= _serviceProvider.GetRequiredService<IContextValue<AuthenticationStateValue?>>();
            return field;
        }
    }

    private TimeProvider TimeProvider
    {
        get
        {
            field ??= _serviceProvider.GetRequiredService<TimeProvider>();
            return field;
        }
    }

    /// <inheritdoc />
    public AuthenticationStateValue? Current => ContextValue.Current;

    /// <inheritdoc />
    public IDisposable Change(AuthenticationStateValue? newValue)
    {
        return ContextValue.Change(newValue);
    }

    /// <inheritdoc />
    public AuthenticationStateValue? InitialState => ContextValue.InitialState;

    /// <inheritdoc />
    public bool IsAuthenticated => ContextValue.Current?.ClaimsPrincipalCurrentUser.GetIsAuthenticated() ?? false;

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = $"Tested via {nameof(ClaimsPrincipalExtensions)}")]
    public UserId? UserId => ContextValue.Current?.ClaimsPrincipalCurrentUser.GetUserId();

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = $"Tested via {nameof(ClaimsPrincipalExtensions)}")]
    public string? UserName => ContextValue.Current?.ClaimsPrincipalCurrentUser.GetUserName();

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = $"Tested via {nameof(ClaimsPrincipalExtensions)}")]
    public string? Email => ContextValue.Current?.ClaimsPrincipalCurrentUser.GetEmail();

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = $"Tested via {nameof(ClaimsPrincipalExtensions)}")]
    public bool EmailVerified => ContextValue.Current?.ClaimsPrincipalCurrentUser.GetEmailVerified() ?? false;

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = $"Tested via {nameof(ClaimsPrincipalExtensions)}")]
    public TenantId? TenantId => ContextValue.Current?.ClaimsPrincipalCurrentUser.GetTenantId();

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = $"Tested via {nameof(ClaimsPrincipalExtensions)}")]
    public string? TenantName => ContextValue.Current?.ClaimsPrincipalCurrentUser.GetTenantName();

    /// <inheritdoc />
    public bool IsImpersonator => ContextValue.Current?.ClaimsPrincipalCurrentUser.GetIsImpersonator() ?? false;

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = $"Tested via {nameof(ClaimsPrincipalExtensions)}")]
    public UserId? ImpersonatorUserId => ContextValue.Current?.ClaimsPrincipalCurrentUser.GetImpersonatorUserId();

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = $"Tested via {nameof(ClaimsPrincipalExtensions)}")]
    public string? ImpersonatorUserName => ContextValue.Current?.ClaimsPrincipalCurrentUser.GetImpersonatorUserName();

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = $"Tested via {nameof(ClaimsPrincipalExtensions)}")]
    public TenantId? ImpersonatorTenantId => ContextValue.Current?.ClaimsPrincipalCurrentUser.GetImpersonatorTenantId();

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = $"Tested via {nameof(ClaimsPrincipalExtensions)}")]
    public string? ImpersonatorTenantName =>
        ContextValue.Current?.ClaimsPrincipalCurrentUser.GetImpersonatorTenantName();

    /// <inheritdoc />
    public string[] Roles => ContextValue.Current?.ClaimsPrincipalCurrentUser.GetRoles() ?? [];

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = $"Tested via {nameof(ClaimsPrincipalExtensions)}")]
    public DateTimeOffset? ExpirationTime => ContextValue.Current?.ClaimsPrincipalCurrentUser.GetExpirationTime();

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = $"Tested via {nameof(ClaimsPrincipalExtensions)}")]
    public DateTimeOffset? IssuedAt => ContextValue.Current?.ClaimsPrincipalCurrentUser.GetIssuedAt();

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = $"Tested via {nameof(ClaimsPrincipalExtensions)}")]
    public DateTimeOffset? NotBefore => ContextValue.Current?.ClaimsPrincipalCurrentUser.GetNotBefore();

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = $"Tested via {nameof(ClaimsPrincipalExtensions)}")]
    public string? JwtId => ContextValue.Current?.ClaimsPrincipalCurrentUser.GetJwtId();

    /// <inheritdoc />
    public bool IsInRole(string roleName)
    {
        return Roles.Contains(roleName, StringComparer.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public async ValueTask<Result<bool, Problem>> HasRightAsync(
        string rightName,
        CancellationToken cancellationToken = default)
    {
        Result<IReadOnlySet<string>, Problem> rights = await GetRightsAsync(cancellationToken);
        if (rights.IsFaulted)
        {
            return rights.Problem;
        }

        return rights.Value.Contains(rightName);
    }

    /// <inheritdoc />
    public async ValueTask<Result<IReadOnlySet<string>, Problem>> GetRightsAsync(
        CancellationToken cancellationToken = default)
    {
        if (!IsAuthenticated)
        {
            return UnauthorizedProblem.Instance;
        }

        string cacheKey = GetCurrentUserRightsCacheKey();

        (bool cacheExists, string[]? cachedRights)
            = await Cache.TryGetValueAsync<string[]>(cacheKey, cancellationToken);

        if (cacheExists && cachedRights != null)
        {
            return new HashSet<string>(cachedRights, StringComparer.OrdinalIgnoreCase);
        }

        Result<IReadOnlySet<string>, Problem> rightsResult
            = await CurrentUserRightsProvider.GetCurrentUserRightsAsync(cancellationToken);
        if (rightsResult.IsFaulted)
        {
            return rightsResult.Problem;
        }

        string[] rights = rightsResult.Value.ToArray();
        CacheEntryOptions? cacheOptions = null;
        bool canCache = true;
        if (ExpirationTime.HasValue)
        {
            TimeSpan remainingLifetime = ExpirationTime.Value - TimeProvider.GetUtcNow();
            if (remainingLifetime <= TimeSpan.Zero)
            {
                canCache = false;
            }
            else
            {
                cacheOptions = new() { Expiration = remainingLifetime };
            }
        }

        if (canCache)
        {
            await Cache.SetAsync(cacheKey, rights, cacheOptions, [GachnangCacheTags.AuthRights], cancellationToken);
        }

        return new HashSet<string>(rights, StringComparer.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public async ValueTask<Problem?> ValidateRightAsync(string rightName, CancellationToken cancellationToken = default)
    {
        Result<bool, Problem> hasRight = await HasRightAsync(rightName, cancellationToken);
        if (hasRight.IsFaulted)
        {
            return hasRight.Problem;
        }

        return hasRight.Value ? null : new ForbiddenProblem(rightName);
    }

    private string GetCurrentUserRightsCacheKey()
    {
        string userId = FormatId(UserId?.Value);
        string tenantId = FormatId(TenantId?.Value);
        string impersonatorUserId = FormatId(ImpersonatorUserId?.Value);
        string impersonatorTenantId = FormatId(ImpersonatorTenantId?.Value);

        return
            $"{nameof(Gachnang)}_{nameof(AuthenticationState)}_CurrentUserRights_{userId}_{tenantId}_{impersonatorUserId}_{impersonatorTenantId}";
    }

    private static string FormatId(Guid? id)
    {
        return id?.ToString("D") ?? "none";
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return
            $"AuthenticationState: IsAuthenticated = {IsAuthenticated}, UserId = {UserId?.Value.ToString() ?? "<NULL>"}, TenantId = {TenantId?.Value.ToString() ?? "<NULL>"}";
    }
}
