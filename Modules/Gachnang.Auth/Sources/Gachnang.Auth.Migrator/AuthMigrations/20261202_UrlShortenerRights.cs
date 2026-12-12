using System.Diagnostics.CodeAnalysis;
using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;
using Gachnang.Core.Common;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Microsoft.Extensions.Logging;

namespace Gachnang.Auth.AuthMigrations;

/// <summary>
///     Migration for creating the rights of module <c>UrlShortener</c> and the roles that carry them.
///     <para>
///         The right names follow the house convention <c>Gachnang.{Module}.Private.{Entity}.{Operation}</c> and are
///         documented in Modules/Gachnang.UrlShortener/README.md; this migration is their snapshot - UrlShortener must not
///         be referenced from this module, so the names are inlined.
///     </para>
///     <para>
///         Seeding only, by decision: the roles are created without a grant to any principal, service account included;
///         assigning <c>UrlShortenerPrivateRead</c> or <c>UrlShortenerPrivateWrite</c> happens exclusively through the
///         administration.
///     </para>
///     <para>
///         Runs on every start, so revoking one of the seeded rights from a seeded role is reverted by the next migrator
///         run.
///     </para>
/// </summary>
[AuthMigration(MigrationName, true)]
[DynamicallyAccessedMembers(
    DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicMethods)]
#pragma warning disable MA0048 // File name must match type name: We want to keep the timestamp in the filename
internal sealed class UrlShortenerRights : Auth.IAuthMigration
#pragma warning restore MA0048
{
    public const string MigrationName = "20261202_UrlShortenerRights";
    private const string RightPrefix = "Gachnang.UrlShortener.Private.ShortUrls.";
    private readonly IAuthRightManager _authRightManager;
    private readonly IAuthRoleManager _authRoleManager;
    private readonly IGuidGenerator _guidGenerator;
    private readonly ILogger<UrlShortenerRights> _logger;

    public UrlShortenerRights(
        IAuthRightManager authRightManager,
        IAuthRoleManager authRoleManager,
        IGuidGenerator guidGenerator,
        ILogger<UrlShortenerRights> logger)
    {
        _authRightManager = authRightManager;
        _authRoleManager = authRoleManager;
        _guidGenerator = guidGenerator;
        _logger = logger;
    }

    public async Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        List<string> allRights =
        [
            RightPrefix + "Create",
            RightPrefix + "Read",
            RightPrefix + "Update",
            RightPrefix + "Delete",
        ];

        Result<Dictionary<string, AuthRight>, Problem> migrateRightsResult
            = await RoleRightMigration.MigrateRightsAsync(
                _authRightManager,
                _guidGenerator,
                _logger,
                allRights,
                cancellationToken);
        if (migrateRightsResult.IsFaulted)
        {
            throw new ProblemException(migrateRightsResult.Problem);
        }

        // dictionary order is load-bearing: MigrateRolesAsync resolves a parent only against roles migrated
        // earlier in the same call, so UrlShortenerPrivateRead must stay listed before its child
        Dictionary<string, RoleRightMigration.RoleRightMapEntry> roleRightMap = new(StringComparer.Ordinal)
        {
            { "UrlShortenerPrivateRead", new([RightPrefix + "Read"], []) },
            {
                "UrlShortenerPrivateWrite",
                new(
                    [RightPrefix + "Create", RightPrefix + "Update", RightPrefix + "Delete"],
                    ["UrlShortenerPrivateRead"])
            },
        };

        Result<Dictionary<string, RoleRightMigration.RoleRightMapResultEntry>, Problem> migrateRolesResult
            = await RoleRightMigration.MigrateRolesAsync(
                _authRightManager,
                _authRoleManager,
                _guidGenerator,
                _logger,
                roleRightMap,
                migrateRightsResult.Value,
                cancellationToken);
        if (migrateRolesResult.IsFaulted)
        {
            throw new ProblemException(migrateRolesResult.Problem);
        }
    }
}
