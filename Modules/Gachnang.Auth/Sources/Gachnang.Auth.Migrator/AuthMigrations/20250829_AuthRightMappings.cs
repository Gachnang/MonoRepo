using System.Diagnostics.CodeAnalysis;
using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;
using Microsoft.Extensions.Logging;

namespace Gachnang.Auth.AuthMigrations;

/// <summary>Migration for updating the rightMappings for module <see cref="Auth" />.</summary>
[AuthMigration(MigrationName, true)]
[DynamicallyAccessedMembers(
    DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicMethods)]
#pragma warning disable MA0048 // File name must match type name: We want to keep the timestamp in the filename
internal sealed class AuthRightMappings : Auth.IAuthMigration
#pragma warning restore MA0048
{
    public const string MigrationName = "20250829_AuthRightMappings";
    private readonly IAuthRightManager _authRightManager;
    private readonly ILogger<AuthRightMappings> _logger;

    public AuthRightMappings(IAuthRightManager authRightManager, ILogger<AuthRightMappings> logger)
    {
        _authRightManager = authRightManager;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting validation & repair of AuthRoleRightMappings");

        (List<AuthRoleRightMapping> added, List<AuthRoleRightMapping> removed)
            = await _authRightManager.ValidateAndUpdateAuthRightMappingsAsync(cancellationToken);

        foreach (AuthRoleRightMapping addedMapping in added)
        {
            _logger.LogWarning(
                $"Had to add {nameof(AuthRoleRightMapping)} with {nameof(AuthRightId)} {{AuthRightId}} and {nameof(AuthRoleId)} {{AuthRoleId}}",
                addedMapping.AuthRightId.Value,
                addedMapping.AuthRoleId);
        }

        foreach (AuthRoleRightMapping removedMapping in removed)
        {
            _logger.LogWarning(
                $"Had to remove {nameof(AuthRoleRightMapping)} with {nameof(AuthRightId)} {{AuthRightId}} and {nameof(AuthRoleId)} {{AuthRoleId}}",
                removedMapping.AuthRightId.Value,
                removedMapping.AuthRoleId);
        }

        _logger.LogInformation("Finished validation & repair of AuthRoleRightMappings");
    }
}
