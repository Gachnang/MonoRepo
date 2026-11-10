using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;
using Gachnang.Core.Common;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;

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

        Result<Dictionary<string, RoleRightMapResultEntry>, Problem> migrateRolesResult =
            await MigrateRolesAsync(migrateRightsResult.Value, cancellationToken);
        if (migrateRolesResult.IsFaulted)
        {
            throw new ProblemException(migrateRolesResult.Problem);
        }
    }

    private static List<string> GetAllRights()
    {
        return AuthRightsPublic.AllRights().Union(AuthRightsPrivate.AllRights(), StringComparer.Ordinal).ToList();
    }

    private static Dictionary<string, RoleRightMapEntry> GetRoleRightMap()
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
                        AuthRightsPrivate.AuthTenants.Read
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
                        AuthRightsPrivate.AuthTenants.Delete
                    ],
                    ["AuthPrivateRead"])
            },
            { AuthRoleConsts.ServiceAccountRoleName, new([], ["AuthPrivateWrite"]) }
        };
    }

    private async Task<Result<Dictionary<string, AuthRight>, Problem>> MigrateRightsAsync(
        CancellationToken cancellationToken = default)
    {
        return await MigrateRightsAsync(GetAllRights(), cancellationToken);
    }

    private async Task<Result<Dictionary<string, AuthRight>, Problem>> MigrateRightsAsync(List<string> rightNames,
        CancellationToken cancellationToken = default)
    {
        Result<IReadOnlyList<AuthRight>, Problem> existingRights =
            await _authRightManager.GetAuthRightByNamesAsync(rightNames, false, cancellationToken);
        if (existingRights.IsFaulted)
        {
            return existingRights.Problem;
        }

        Dictionary<string, AuthRight> resultRights = new(rightNames.Count, StringComparer.Ordinal);

        foreach (string rightName in rightNames)
        {
            AuthRight? authRight = existingRights.Value.FirstOrDefault(r => r.RightName.Equals(
                rightName,
                StringComparison.OrdinalIgnoreCase));

            if (authRight == null)
            {
                Result<AuthRight, Problem> authRightAddResult = await _authRightManager.CreateAuthRightAsync(
                    new() { Id = new(_guidGenerator.Create()), RightName = rightName },
                    cancellationToken);

                if (authRightAddResult.IsFaulted)
                {
                    return authRightAddResult.Problem;
                }

                authRight = authRightAddResult.Value;
                _logger.LogInformation("Creating new auth right: {AuthRightName}", authRight.RightName);
            }
            else
            {
                bool hasChanges = false;
                if (!authRight.RightName.Equals(rightName, StringComparison.Ordinal))
                {
                    authRight.RightName = rightName;
                    hasChanges = true;
                }

                if (hasChanges)
                {
                    Result<AuthRight, Problem> authRightUpdateResult =
                        await _authRightManager.UpdateAuthRightAsync(authRight, cancellationToken);

                    if (authRightUpdateResult.IsFaulted)
                    {
                        return authRightUpdateResult.Problem;
                    }

                    _logger.LogInformation("Updating auth right: {AuthRightName}", authRight.RightName);
                    authRight = authRightUpdateResult.Value;
                }
            }

            resultRights.Add(authRight.RightName, authRight);
        }

        return resultRights;
    }

    private async Task<Result<Dictionary<string, RoleRightMapResultEntry>, Problem>> MigrateRolesAsync(
        IReadOnlyDictionary<string, AuthRight> rights, CancellationToken cancellationToken = default)
    {
        Dictionary<string, RoleRightMapEntry> map = GetRoleRightMap();
        Dictionary<string, RoleRightMapResultEntry> result = new(map.Count, StringComparer.Ordinal);

        IReadOnlyList<AuthRole> roles = await _authRoleManager.GetRolesAsync(cancellationToken);

        foreach (KeyValuePair<string, RoleRightMapEntry> mapEntry in map)
        {
            Result<RoleRightMapResultEntry, Problem> migrateRoleResult = await MigrateRoleAsync(
                mapEntry.Key,
                mapEntry.Value,
                roles.FirstOrDefault(r => r.Name.Equals(mapEntry.Key, StringComparison.OrdinalIgnoreCase)),
                rights,
                result,
                cancellationToken);

            if (migrateRoleResult.IsFaulted)
            {
                return migrateRoleResult.Problem;
            }

            result[mapEntry.Key] = migrateRoleResult.Value;
        }

        return result;
    }

    private async Task<Result<RoleRightMapResultEntry, Problem>> MigrateRoleAsync(string roleName,
        RoleRightMapEntry mapEntry, AuthRole? authRole, IReadOnlyDictionary<string, AuthRight> rights,
        IReadOnlyDictionary<string, RoleRightMapResultEntry> map, CancellationToken cancellationToken = default)
    {
        // Role itself
        bool roleExists = authRole != null;
        if (!roleExists)
        {
            authRole = new() { Id = _guidGenerator.Create(), Name = roleName };
            IdentityResult authRoleCreateResult = await _authRoleManager.CreateAsync(authRole);
            if (!authRoleCreateResult.Succeeded)
            {
                return new Problem
                {
                    Title = $"Could not create Role {roleName}",
                    Detail = string.Join(Environment.NewLine, authRoleCreateResult.Errors)
                };
            }

            _logger.LogInformation("Creating new auth role: {AuthRoleName}", authRole.Name);
        }
        else
        {
            bool hasChanges = false;
            if (!authRole!.Name.Equals(roleName, StringComparison.Ordinal))
            {
                authRole.Name = roleName;
                hasChanges = true;
            }

            if (hasChanges)
            {
                IdentityResult authRoleUpdateResult = await _authRoleManager.UpdateAsync(authRole);
                if (!authRoleUpdateResult.Succeeded)
                {
                    return new Problem
                    {
                        Title = $"Could not create Role {roleName}",
                        Detail = string.Join(Environment.NewLine, authRoleUpdateResult.Errors)
                    };
                }

                _logger.LogInformation("Updating auth role: {AuthRoleName}", authRole.Name);
            }
        }

        // RoleRights
        List<AuthRoleRight> roleRights;
        if (mapEntry.Rights.Length > 0)
        {
            if (roleExists)
            {
                Result<IReadOnlyList<AuthRoleRight>, Problem> roleRightsResult =
                    await _authRightManager.GetAuthRightsByRoleIdAsync(new(authRole.Id), cancellationToken);
                if (roleRightsResult.IsFaulted)
                {
                    return roleRightsResult.Problem;
                }

                roleRights = roleRightsResult.Value.ToList();
            }
            else
            {
                roleRights = new(mapEntry.Rights.Length);
            }

            foreach (string rightName in mapEntry.Rights)
            {
                if (!rights.TryGetValue(rightName, out AuthRight? authRight))
                {
                    return new Problem
                    {
                        Title = $"Could not find right '{rightName}' for role '{roleName}'",
                        Detail =
                            $"The right is missing in the provided rights dictionary. Make sure 'GetAllRights' contains the right '{rightName}'."
                    };
                }

                if (roleRights.All(rr => rr.AuthRightId != authRight.Id))
                {
                    Result<AuthRoleRight, Problem> addRoleRightResult =
                        await _authRightManager.AddAuthRightToAuthRoleAsync(
                            new(authRole.Id),
                            authRight.Id,
                            cancellationToken);
                    if (addRoleRightResult.IsFaulted)
                    {
                        return addRoleRightResult.Problem;
                    }

                    roleRights.Add(addRoleRightResult.Value);
                    _logger.LogInformation(
                        "Adding right '{AuthRightName}' to role '{AuthRoleName}'",
                        authRight.RightName,
                        authRole.Name);
                }
            }
        }
        else
        {
            roleRights = new(0);
        }

        // RoleRoleRights
        List<AuthRoleRoleRight> roleRoles;
        if (mapEntry.Roles.Length > 0)
        {
            if (roleExists)
            {
                Result<IReadOnlyList<AuthRoleRoleRight>, Problem> roleRolesResult =
                    await _authRoleManager.GetAuthRoleRoleRightByChildAsync(new(authRole.Id), cancellationToken);
                if (roleRolesResult.IsFaulted)
                {
                    return roleRolesResult.Problem;
                }

                roleRoles = roleRolesResult.Value.ToList();
            }
            else
            {
                roleRoles = new(mapEntry.Roles.Length);
            }

            foreach (string roleRoleName in mapEntry.Roles)
            {
                if (!map.TryGetValue(roleRoleName, out RoleRightMapResultEntry? roleRightMapEntry))
                {
                    return new Problem
                    {
                        Title = $"Could not find role '{roleRoleName}'",
                        Detail =
                            $"The role is missing in the provided role dictionary. Make sure 'GetRoleRightMap' contains the role and is define before '{roleName}'."
                    };
                }

                if (roleRoles.All(rr => rr.ParentRoleId != roleRightMapEntry.Role.Id))
                {
                    Result<AuthRoleRoleRight, Problem> addRoleRoleRightResult =
                        await _authRoleManager.AddInheritanceAsync(
                            new(roleRightMapEntry.Role.Id),
                            new(authRole.Id),
                            cancellationToken);
                    if (addRoleRoleRightResult.IsFaulted)
                    {
                        return addRoleRoleRightResult.Problem;
                    }

                    roleRoles.Add(addRoleRoleRightResult.Value);
                    _logger.LogInformation(
                        "Adding parent role '{AuthRoleNameParent}' to child role '{AuthRoleNameChild}'",
                        roleRightMapEntry.Role.Name,
                        authRole.Name);
                }
            }
        }
        else
        {
            roleRoles = new(0);
        }

        return new RoleRightMapResultEntry(authRole, roleRights, roleRoles);
    }

    private sealed record RoleRightMapEntry
    {
        public RoleRightMapEntry(string[] Rights, string[] Roles)
        {
            this.Rights = Rights;
            this.Roles = Roles;
        }

        public string[] Rights { get; init; }
        public string[] Roles { get; init; }

        public void Deconstruct(out string[] Rights, out string[] Roles)
        {
            Rights = this.Rights;
            Roles = this.Roles;
        }
    }

    private sealed record RoleRightMapResultEntry
    {
        public RoleRightMapResultEntry(AuthRole Role, IReadOnlyList<AuthRoleRight> RoleRights,
            IReadOnlyList<AuthRoleRoleRight> RoleRoles)
        {
            this.Role = Role;
            this.RoleRights = RoleRights;
            this.RoleRoles = RoleRoles;
        }

        public AuthRole Role { get; init; }
        public IReadOnlyList<AuthRoleRight> RoleRights { get; init; }
        public IReadOnlyList<AuthRoleRoleRight> RoleRoles { get; init; }

        public void Deconstruct(out AuthRole Role, out IReadOnlyList<AuthRoleRight> RoleRights,
            out IReadOnlyList<AuthRoleRoleRight> RoleRoles)
        {
            Role = this.Role;
            RoleRights = this.RoleRights;
            RoleRoles = this.RoleRoles;
        }
    }
}