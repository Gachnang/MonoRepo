using System.Collections.Immutable;
using System.Security.Claims;
using Gachnang.Auth.AuthApplications;
using Gachnang.Auth.AuthScopes;
using Gachnang.Auth.AuthUsers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using OpenIddict.Core;

namespace Gachnang.Auth.AuthAuthorizations;

internal sealed class AuthAuthorizationManager : OpenIddictAuthorizationManager<AuthAuthorization>,
    IAuthAuthorizationManager
{
    private readonly IAuthScopeManager _scopeManager;
    private readonly IAuthUserClaimsPrincipalFactory _userClaimsPrincipalFactory;

    public AuthAuthorizationManager(
        IOpenIddictAuthorizationCache<AuthAuthorization> cache,
        IAuthUserClaimsPrincipalFactory userClaimsPrincipalFactory,
        IAuthScopeManager scopeManager,
        ILogger<AuthAuthorizationManager> logger,
        IOptionsMonitor<OpenIddictCoreOptions> options,
        IOpenIddictAuthorizationStore<AuthAuthorization> store) : base(cache, logger, options, store)
    {
        _userClaimsPrincipalFactory = userClaimsPrincipalFactory;
        _scopeManager = scopeManager;
    }

    /// <inheritdoc />
    public async ValueTask<ClaimsPrincipal> AuthorizeAsync(
        AuthUser user,
        AuthApplication application,
        ImmutableArray<string> scopes,
        AuthUserTenant? userTenant = null,
        CancellationToken cancellationToken = default)
    {
        AuthAuthorization? authorization = (await FindAsync(
                user.Id.ToString(),
                application.Id.ToString(),
                OpenIddictConstants.Statuses.Valid,
                OpenIddictConstants.AuthorizationTypes.Permanent,
                scopes,
                cancellationToken)
            .ToListAsync(cancellationToken)).LastOrDefault();

        ClaimsPrincipal identity = await _userClaimsPrincipalFactory.CreateAsync(user, null, userTenant);
        identity.SetScopes(scopes);
        identity.SetResources(
            await _scopeManager
                .ListResourcesAsync(identity.GetScopes(), cancellationToken)
                .ToListAsync(cancellationToken));

        if (authorization == null)
        {
            await CreateAsync(
                identity,
                user.Id.ToString(),
                application.Id.ToString(),
                OpenIddictConstants.AuthorizationTypes.Permanent,
                identity.GetScopes(),
                cancellationToken);
        }

        return identity;
    }
}
