using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Gachnang.Auth.AuthApplications;
using Gachnang.Core.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;

namespace Gachnang.Auth.AuthMigrations;

/// <summary>Migration for creating or updating the clients.</summary>
[AuthMigration(MigrationName, true)]
[DynamicallyAccessedMembers(
    DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicMethods)]
#pragma warning disable MA0048 // File name must match type name: We want to keep the timestamp in the filename
internal sealed class AuthClient : Auth.IAuthMigration
#pragma warning restore MA0048
{
    public const string MigrationName = "20250722_AuthClient";

    private static readonly string AllPermissionsString = GetAllPermissionsString();

    private readonly IAuthApplicationManager _applicationManager;
    private readonly IAuthUnitOfWork _authUnitOfWork;
    private readonly ILogger<AuthClient> _logger;
    private readonly IOptions<AuthMigratorOptions> _options;

    public AuthClient(
        IAuthApplicationManager applicationManager,
        IAuthUnitOfWork authUnitOfWork,
        IOptions<AuthMigratorOptions> options,
        ILogger<AuthClient> logger)
    {
        _applicationManager = applicationManager;
        _authUnitOfWork = authUnitOfWork;
        _options = options;
        _logger = logger;
    }

    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification
            = "42 lines over the limit of 60; the loop creates or updates each configured client (secret, display name, redirect URIs, permissions) and validates it in one place; splitting the create and update paths into helpers would duplicate the validation step and scatter the per-client flow.")]
    public async Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        using IDisposable softDeleteFilter = _authUnitOfWork.DatabaseFilters.SoftDelete.Disable();
        using IDisposable softDeleteTrigger = _authUnitOfWork.DatabaseFilters.OwnedByTenant.Disable();
        using IDisposable ownedByTenant = _authUnitOfWork.DatabaseFilters.OwnedByTenant.Disable();

        foreach (AuthMigratorOptions.AuthMigratorOptionClient clientOption in _options.Value.Clients)
        {
            _logger.LogDebug("Migrating application for client {AuthApplicationClientId}", clientOption.ClientId);

            AuthApplication? application
                = await _applicationManager.FindByClientIdAsync(clientOption.ClientId, cancellationToken);
            if (application == null)
            {
                application = new()
                {
                    ClientId = clientOption.ClientId,
                    DisplayName = clientOption.DisplayName,
                    ConsentType = OpenIddictConstants.ConsentTypes.Implicit,
                    RedirectUris = clientOption.RedirectUris ?? "[]",
                    Permissions = clientOption.Permissions ?? AllPermissionsString,
                };

                await _applicationManager.CreateAsync(application, clientOption.ClientSecret, cancellationToken);
                await _applicationManager.SetClientSecretAsync(
                    application,
                    clientOption.ClientSecret,
                    cancellationToken);

                List<ValidationResult> validationResult = await _applicationManager
                    .ValidateAsync(application, cancellationToken)
                    .ToListAsync(cancellationToken);
                if (validationResult.Count > 0)
                {
                    _logger.LogWarning(
                        "Validation failed for application {AuthApplicationClientId}: {ValidationErrors}",
                        clientOption.ClientId,
                        string.Join(", ", validationResult));
                }

                _logger.LogInformation(
                    "Created new application for client {AuthApplicationClientId}",
                    clientOption.ClientId);
            }
            else
            {
                bool needUpdate = false;
                if (!await _applicationManager.ValidateClientSecretAsync(
                        application,
                        clientOption.ClientSecret,
                        cancellationToken))
                {
                    await _applicationManager.SetClientSecretAsync(
                        application,
                        clientOption.ClientSecret,
                        cancellationToken);
                    needUpdate = true;
                }

                if (!string.Equals(application.DisplayName, clientOption.DisplayName, StringComparison.Ordinal))
                {
                    application.DisplayName = clientOption.DisplayName;
                    needUpdate = true;
                }

                if (!string.Equals(
                        application.RedirectUris,
                        clientOption.RedirectUris ?? "[]",
                        StringComparison.Ordinal))
                {
                    application.RedirectUris = clientOption.RedirectUris ?? "[]";
                    needUpdate = true;
                }

                if (!string.Equals(
                        application.Permissions,
                        clientOption.Permissions ?? AllPermissionsString,
                        StringComparison.Ordinal))
                {
                    application.Permissions = clientOption.Permissions ?? AllPermissionsString;
                    needUpdate = true;
                }

                List<ValidationResult> validationResult = await _applicationManager
                    .ValidateAsync(application, cancellationToken)
                    .ToListAsync(cancellationToken);
                if (validationResult.Count > 0)
                {
                    _logger.LogWarning(
                        "Validation failed for application {AuthApplicationClientId}: {ValidationErrors}",
                        clientOption.ClientId,
                        string.Join(", ", validationResult));
                }

                if (needUpdate)
                {
                    await _applicationManager.UpdateAsync(application, cancellationToken);
                    _logger.LogInformation(
                        "Updated application for client {AuthApplicationClientId}",
                        clientOption.ClientId);
                }
            }
        }
    }

    private static string GetAllPermissionsString()
    {
        return JsonSerializer.Serialize(GetAllPermissions().ToList());
    }

    private static IEnumerable<string> GetAllPermissions()
    {
        return Enumerable.Union(
            [
                OpenIddictConstants.Permissions.Endpoints.Authorization,
                OpenIddictConstants.Permissions.Endpoints.DeviceAuthorization,
                OpenIddictConstants.Permissions.Endpoints.EndSession,
                OpenIddictConstants.Permissions.Endpoints.Introspection,
                OpenIddictConstants.Permissions.Endpoints.PushedAuthorization,
                OpenIddictConstants.Permissions.Endpoints.Revocation,
                OpenIddictConstants.Permissions.Endpoints.Token,

                OpenIddictConstants.Permissions.GrantTypes.AuthorizationCode,
                OpenIddictConstants.Permissions.GrantTypes.ClientCredentials,
                OpenIddictConstants.Permissions.GrantTypes.DeviceCode,
                OpenIddictConstants.Permissions.GrantTypes.Implicit,
                OpenIddictConstants.Permissions.GrantTypes.Password,
                OpenIddictConstants.Permissions.GrantTypes.RefreshToken,

                OpenIddictConstants.Permissions.ResponseTypes.Code,
                OpenIddictConstants.Permissions.ResponseTypes.CodeIdToken,
                OpenIddictConstants.Permissions.ResponseTypes.CodeIdTokenToken,
                OpenIddictConstants.Permissions.ResponseTypes.CodeToken,
                OpenIddictConstants.Permissions.ResponseTypes.IdToken,
                OpenIddictConstants.Permissions.ResponseTypes.IdTokenToken,
                OpenIddictConstants.Permissions.ResponseTypes.None,
                OpenIddictConstants.Permissions.ResponseTypes.Token,

                OpenIddictConstants.Permissions.Scopes.Address,
                OpenIddictConstants.Permissions.Scopes.Email,
                OpenIddictConstants.Permissions.Scopes.Phone,
                OpenIddictConstants.Permissions.Scopes.Profile,
                OpenIddictConstants.Permissions.Scopes.Roles,
            ],
            GachnangScopes.AllScopes.Select(static scope => $"{OpenIddictConstants.Permissions.Prefixes.Scope}{scope}"),
            StringComparer.Ordinal);
    }
}
