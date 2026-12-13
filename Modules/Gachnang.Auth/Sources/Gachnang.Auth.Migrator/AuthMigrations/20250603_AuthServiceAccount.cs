using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;
using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthUsers;
using Gachnang.Auth.Extensions;
using Gachnang.Core.Common;
using Gachnang.Core.Extensions;
using Gachnang.Core.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Gachnang.Auth.AuthMigrations;

/// <summary>Migration for creating or updating the service account used by the migrator.</summary>
[AuthMigration(MigrationName, true)]
[DynamicallyAccessedMembers(
    DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicMethods)]
#pragma warning disable MA0048 // File name must match type name: We want to keep the timestamp in the filename
internal sealed class AuthServiceAccount : Auth.IAuthMigration
#pragma warning restore MA0048
{
    public const string MigrationName = "20250603_AuthServiceAccount";
    private readonly IAuthRoleManager _authRoleManager;
    private readonly IAuthUnitOfWork _authUnitOfWork;

    private readonly IAuthUserManager _authUserManager;
    private readonly IGuidGenerator _guidGenerator;
    private readonly ILogger<AuthServiceAccount> _logger;
    private readonly AuthMigratorOptions _options;
    private readonly IServiceProvider _serviceProvider;

    public AuthServiceAccount(
        IAuthUserManager authUserManager,
        IAuthRoleManager authRoleManager,
        IAuthUnitOfWork authUnitOfWork,
        IServiceProvider serviceProvider,
        IOptions<AuthMigratorOptions> options,
        IGuidGenerator guidGenerator,
        ILogger<AuthServiceAccount> logger)
    {
        _authUserManager = authUserManager;
        _authRoleManager = authRoleManager;

        _authUnitOfWork = authUnitOfWork;
        _serviceProvider = serviceProvider;
        _guidGenerator = guidGenerator;
        _logger = logger;
        _options = options.Value;
    }

    /// <inheritdoc />
    public async Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        using IDisposable softDelete = _authUnitOfWork.DatabaseFilters.SoftDelete.Disable();
        using IDisposable ownedByTenant = _authUnitOfWork.DatabaseFilters.OwnedByTenant.Disable();

        // get option
        AuthMigratorOptions.AuthMigratorOptionServiceAccount? migrationServiceAccountOption
            = _options.ServiceAccounts.FirstOrDefault(x => x.ServiceAccountName.Equals(
                _options.ServiceAccountAuthMigratorName,
                StringComparison.OrdinalIgnoreCase));

        if (migrationServiceAccountOption == null)
        {
            throw new InvalidOperationException(
                $"The service account from config \"{nameof(_options.ServiceAccountAuthMigratorName)}\"=\"{_options.ServiceAccountAuthMigratorName}\" could not be found in config \"{nameof(_options.ServiceAccounts)}\". Make sure to add the missing service account to the list");
        }

        // role
        AuthRole serviceAccountRole = await GetOrCreateServiceAccountRoleAsync(cancellationToken);

        // service account for the migrator itself
        await CreateOrUpdateServiceAccountAsync(migrationServiceAccountOption, serviceAccountRole, cancellationToken);

        // change current user
        ClaimsPrincipal claimsPrincipal
            = await AuthMigratorRunner.GetServiceAccountClaimsPrincipalAsync(_serviceProvider);
        using (_ = _serviceProvider.GetRequiredService<IAuthenticationState>().Change(new(claimsPrincipal)))
        {
            List<Exception> exceptions = new();
            foreach (AuthMigratorOptions.AuthMigratorOptionServiceAccount serviceAccountOption in _options
                         .ServiceAccounts)
            {
                if (serviceAccountOption.ServiceAccountName.Equals(
                        _options.ServiceAccountAuthMigratorName,
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                try
                {
                    await CreateOrUpdateServiceAccountAsync(
                        serviceAccountOption,
                        serviceAccountRole,
                        cancellationToken);
                }
                catch (Exception exception)
                {
                    exceptions.Add(exception);
                }
            }

            if (exceptions.Count > 0)
            {
                throw new AggregateException(exceptions);
            }
        }
    }

    private async Task<AuthRole> GetOrCreateServiceAccountRoleAsync(CancellationToken cancellationToken = default)
    {
        AuthRole? serviceAccountRole = await _authRoleManager.FindByNameAsync(AuthRoleConsts.ServiceAccountRoleName);
        cancellationToken.ThrowIfCancellationRequested();

        if (serviceAccountRole == null)
        {
            serviceAccountRole = new() { Id = _guidGenerator.Create(), Name = AuthRoleConsts.ServiceAccountRoleName };

            IdentityResult createRoleResult = await _authRoleManager.CreateAsync(serviceAccountRole);
            if (!createRoleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Failed to create service account role:\n" + createRoleResult.Errors.ParseToString());
            }

            _logger.LogInformation("Created service account role: {AuthRoleName}", serviceAccountRole.Name);
        }

        if (serviceAccountRole.IsDeleted)
        {
            serviceAccountRole.Undelete();

            IdentityResult updateRoleResult = await _authRoleManager.UpdateAsync(serviceAccountRole);
            if (!updateRoleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Failed to update service account role:\n" + updateRoleResult.Errors.ParseToString());
            }

            _logger.LogInformation("Restored service account role: {AuthRoleName}", serviceAccountRole.Name);
        }

        return serviceAccountRole;
    }

    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification
            = "52 lines over the limit of 60; the idempotent migration step creates or restores the service account and then syncs password, email and role membership in sequence; the guard clauses read as a checklist and splitting would scatter the hasChanged tracking.")]
    private async Task<AuthUser> CreateOrUpdateServiceAccountAsync(
        AuthMigratorOptions.AuthMigratorOptionServiceAccount serviceAccountOption,
        AuthRole serviceAccountRole,
        CancellationToken cancellationToken = default)
    {
        AuthUser? serviceAccount = await _authUserManager.FindByNameAsync(serviceAccountOption.ServiceAccountName);
        cancellationToken.ThrowIfCancellationRequested();

        bool hasChanged = false;
        if (serviceAccount == null)
        {
            serviceAccount = new()
            {
                Id = _guidGenerator.Create(),
                UserName = serviceAccountOption.ServiceAccountName,
                Email = serviceAccountOption.ServiceAccountEmail,
            };

            IdentityResult createUserResult = await _authUserManager.CreateAsync(serviceAccount);
            if (!createUserResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Failed to create service account:\n" + createUserResult.Errors.ParseToString());
            }

            _logger.LogInformation("Create service account: {ServiceAccountName}", serviceAccount.UserName);
        }

        if (serviceAccount.IsDeleted)
        {
            serviceAccount.Undelete();
            IdentityResult updateUserResult = await _authUserManager.UpdateAsync(serviceAccount);
            if (!updateUserResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Failed to restore service account:\n" + updateUserResult.Errors.ParseToString());
            }

            hasChanged = true;
            _logger.LogInformation("Restore service account: {ServiceAccountName}", serviceAccount.UserName);
        }

        // password
        bool hasPassword = await _authUserManager.HasPasswordAsync(serviceAccount);
        if (string.IsNullOrEmpty(serviceAccountOption.ServiceAccountPassword) && hasPassword)
        {
            // remove password if not set
            await _authUserManager.RemovePasswordAsync(serviceAccount);
            hasChanged = true;
            _logger.LogInformation(
                "Remove password for service account: {ServiceAccountName}",
                serviceAccount.UserName);
        }

        if (!string.IsNullOrEmpty(serviceAccountOption.ServiceAccountPassword) &&
            !await _authUserManager.CheckPasswordAsync(serviceAccount, serviceAccountOption.ServiceAccountPassword))
        {
            // set password
            if (hasPassword)
            {
                await _authUserManager.RemovePasswordAsync(serviceAccount);
            }

            IdentityResult setPasswordResult = await _authUserManager.AddPasswordAsync(
                serviceAccount,
                serviceAccountOption.ServiceAccountPassword);
            if (!setPasswordResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Failed to set service account password:\n" + setPasswordResult.Errors.ParseToString());
            }

            hasChanged = true;
            _logger.LogInformation("Set password for service account: {ServiceAccountName}", serviceAccount.UserName);
        }

        // email
        if (!string.Equals(serviceAccount.Email, serviceAccountOption.ServiceAccountEmail, StringComparison.Ordinal))
        {
            IdentityResult updateEmailResult = await _authUserManager.SetEmailAsync(
                serviceAccount,
                serviceAccountOption.ServiceAccountEmail);
            if (!updateEmailResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Failed to update service account email:\n" + updateEmailResult.Errors.ParseToString());
            }

            hasChanged = true;
            _logger.LogInformation("Set email for service account: {ServiceAccountName}", serviceAccount.UserName);
        }

        // roles
        if (!await _authUserManager.IsInRoleAsync(serviceAccount, serviceAccountRole.Name))
        {
            IdentityResult addToRoleResult
                = await _authUserManager.AddToRoleAsync(serviceAccount, serviceAccountRole.Name);
            if (!addToRoleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Failed to add service account to migrator role:\n" + addToRoleResult.Errors.ParseToString());
            }

            hasChanged = true;
            _logger.LogInformation(
                "Add service account to service account role: {ServiceAccountName}",
                serviceAccount.UserName);
        }

        if (hasChanged)
        {
            await _authUserManager.UpdateAsync(serviceAccount);
            _logger.LogDebug("Changes saved: {ServiceAccountName}", serviceAccount.UserName);
        }

        return serviceAccount;
    }
}
