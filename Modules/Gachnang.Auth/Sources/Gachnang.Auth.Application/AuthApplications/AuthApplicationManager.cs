using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using OpenIddict.Core;

namespace Gachnang.Auth.AuthApplications;

internal sealed class AuthApplicationManager : OpenIddictApplicationManager<AuthApplication>, IAuthApplicationManager
{
    public AuthApplicationManager(
        IOpenIddictApplicationCache<AuthApplication> cache,
        ILogger<AuthApplicationManager> logger,
        IOptionsMonitor<OpenIddictCoreOptions> options,
        IOpenIddictApplicationStore<AuthApplication> store) : base(cache, logger, options, store)
    {
    }

    /// <inheritdoc />
    public async ValueTask SetClientSecretAsync(
        AuthApplication application,
        string secret,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrEmpty(secret))
        {
            secret = await ObfuscateClientSecretAsync(secret, cancellationToken);
            await Store.SetClientSecretAsync(application, secret, cancellationToken);
        }
    }
}