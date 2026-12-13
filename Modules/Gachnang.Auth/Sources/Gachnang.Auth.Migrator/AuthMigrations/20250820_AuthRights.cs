using System.Diagnostics.CodeAnalysis;
using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;
using Gachnang.Core.Common;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Microsoft.Extensions.Logging;

namespace Gachnang.Auth.AuthMigrations;

/// <summary>
///     Migration for creating or updating the rights for module <see cref="Auth" />.
///     <para>
///         It does not remove or delete rights or roles not defined in <see cref="GetRoleRightMap" />. The migrator only
///         make sure, the predefined rights and roles exists and are correctly mapped.
///     </para>
///     <para>
///         You can add new rights to the lists in <see cref="GetAllRights" /> and <see cref="GetRoleRightMap" /> to have
///         them created/updated automatically and assigned to defined roles on the next migration run.
///     </para>
/// </summary>
[AuthMigration(MigrationName, true)]
[DynamicallyAccessedMembers(
    DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicMethods)]
#pragma warning disable MA0048 // File name must match type name: We want to keep the timestamp in the filename
internal sealed class AuthRights : Auth.IAuthMigration
#pragma warning restore MA0048
{
    public const string MigrationName = "20250820_AuthRights";
    private readonly IAuthRightManager _authRightManager;
    private readonly IAuthRoleManager _authRoleManager;
    private readonly IGuidGenerator _guidGenerator;
    private readonly ILogger<AuthRights> _logger;

    public AuthRights(
        IAuthRightManager authRightManager,
        IAuthRoleManager authRoleManager,
        IGuidGenerator guidGenerator,
        ILogger<AuthRights> logger)
    {
        _authRightManager = authRightManager;
        _authRoleManager = authRoleManager;
        _guidGenerator = guidGenerator;
        _logger = logger;
    }

    public async Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        Result<Dictionary<string, AuthRight>, Problem>
            migrateRightsResult = await MigrateRightsAsync(cancellationToken);
        if (migrateRightsResult.IsFaulted)
        {
            throw new ProblemException(migrateRightsResult.Problem);
        }

        Result<Dictionary<string, RoleRightMigration.RoleRightMapResultEntry>, Problem> migrateRolesResult
            = await MigrateRolesAsync(migrateRightsResult.Value, cancellationToken);
        if (migrateRolesResult.IsFaulted)
        {
            throw new ProblemException(migrateRolesResult.Problem);
        }
    }

    private static List<string> GetAllRights()
    {
        return AuthRightsPublic.AllRights().Union(AuthRightsPrivate.AllRights(), StringComparer.Ordinal).ToList();
    }

    private static Dictionary<string, RoleRightMigration.RoleRightMapEntry> GetRoleRightMap()
    {
        return new(StringComparer.Ordinal)
        {
            { "AuthPublicRead", new([AuthRightsPublic.AuthRoles.Read], []) },
            {
                "AuthPrivateRead", new(
                    [
                        AuthRightsPrivate.AuthRights.Read,
                        AuthRightsPrivate.AuthRoles.Read,
                        AuthRightsPrivate.AuthRoleRights.Read,
                        AuthRightsPrivate.AuthRoleRoleRights.Read,
                        AuthRightsPrivate.AuthRoleClaims.Read,
                        AuthRightsPrivate.AuthUsers.Read,
                        AuthRightsPrivate.AuthTenants.Read,
                    ],
                    ["AuthPublicRead"])
            },
            {
                "AuthPrivateWrite", new(
                    [
                        AuthRightsPrivate.AuthRights.Create,
                        AuthRightsPrivate.AuthRights.Update,
                        AuthRightsPrivate.AuthRights.Delete,
                        AuthRightsPrivate.AuthRoles.Create,
                        AuthRightsPrivate.AuthRoles.Update,
                        AuthRightsPrivate.AuthRoles.Delete,
                        AuthRightsPrivate.AuthRoleRights.Create,
                        AuthRightsPrivate.AuthRoleRights.Delete,
                        AuthRightsPrivate.AuthRoleRoleRights.Create,
                        AuthRightsPrivate.AuthRoleRoleRights.Delete,
                        AuthRightsPrivate.AuthRoleClaims.Create,
                        AuthRightsPrivate.AuthRoleClaims.Delete,
                        AuthRightsPrivate.AuthUsers.Create,
                        AuthRightsPrivate.AuthUsers.Update,
                        AuthRightsPrivate.AuthUsers.Delete,
                        AuthRightsPrivate.AuthTenants.Create,
                        AuthRightsPrivate.AuthTenants.Update,
                        AuthRightsPrivate.AuthTenants.Delete,
                    ],
                    ["AuthPrivateRead"])
            },
            { AuthRoleConsts.ServiceAccountRoleName, new([], ["AuthPrivateWrite"]) },
        };
    }

    private async Task<Result<Dictionary<string, AuthRight>, Problem>> MigrateRightsAsync(
        CancellationToken cancellationToken = default)
    {
        return await RoleRightMigration.MigrateRightsAsync(
            _authRightManager,
            _guidGenerator,
            _logger,
            GetAllRights(),
            cancellationToken);
    }

    private async Task<Result<Dictionary<string, RoleRightMigration.RoleRightMapResultEntry>, Problem>>
        MigrateRolesAsync(IReadOnlyDictionary<string, AuthRight> rights, CancellationToken cancellationToken = default)
    {
        return await RoleRightMigration.MigrateRolesAsync(
            _authRightManager,
            _authRoleManager,
            _guidGenerator,
            _logger,
            GetRoleRightMap(),
            rights,
            cancellationToken);
    }
}
