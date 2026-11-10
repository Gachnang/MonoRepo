using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using OpenIddict.Core;

namespace Gachnang.Auth.AuthScopes;

internal sealed class AuthScopeManager : OpenIddictScopeManager<AuthScope>, IAuthScopeManager
{
    public AuthScopeManager(
        IOpenIddictScopeCache<AuthScope> cache,
        ILogger<AuthScopeManager> logger,
        IOptionsMonitor<OpenIddictCoreOptions> options,
        IOpenIddictScopeStore<AuthScope> store) : base(cache, logger, options, store)
    {
    }
}