using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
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

    private IAuthorisation? _authorisation;

    private IContextValue<AuthenticationStateValue?>? _contextValue;

    /// <summary>Creates a new <see cref="AuthenticationState" /> object.</summary>
    public AuthenticationState(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    private IAuthorisation Authorisation
    {
        get
        {
            _authorisation ??= _serviceProvider.GetRequiredService<IAuthorisation>();
            return _authorisation;
        }
    }

    private IContextValue<AuthenticationStateValue?> ContextValue
    {
        get
        {
            _contextValue ??= _serviceProvider.GetRequiredService<IContextValue<AuthenticationStateValue?>>();
            return _contextValue;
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
    public ValueTask<Result<bool, Problem>> HasRightAsync(
        string rightName,
        CancellationToken cancellationToken = default)
    {
        return Authorisation.HasRightAsync(rightName, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<Result<IReadOnlySet<string>, Problem>> GetRightsAsync(
        CancellationToken cancellationToken = default)
    {
        return Authorisation.GetRightsAsync(cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<Problem?> ValidateRightAsync(string rightName, CancellationToken cancellationToken = default)
    {
        return Authorisation.ValidateRightAsync(rightName, cancellationToken);
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return
            $"AuthenticationState: IsAuthenticated = {IsAuthenticated}, UserId = {UserId?.Value.ToString() ?? "<NULL>"}, TenantId = {TenantId?.Value.ToString() ?? "<NULL>"}";
    }
}
