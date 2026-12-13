using System.Diagnostics.CodeAnalysis;
using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;
using Gachnang.Core.Common;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Gachnang.Auth.AuthMigrations;

/// <summary>
///     Shared seeding logic for data migrations that create rights and map them to roles.
///     <para>It never removes rights or roles; it only makes sure the given rights, roles and mappings exist.</para>
///     <para>
///         A parent in <c>RoleRightMapEntry.Roles</c> resolves only against roles migrated earlier in the same call;
///         inheritance from a role owned by another migration cannot be expressed.
///     </para>
/// </summary>
internal static class RoleRightMigration
{
    public static async Task<Result<Dictionary<string, AuthRight>, Problem>> MigrateRightsAsync(
        IAuthRightManager authRightManager,
        IGuidGenerator guidGenerator,
        ILogger logger,
        List<string> rightNames,
        CancellationToken cancellationToken = default)
    {
        Result<IReadOnlyList<AuthRight>, Problem> existingRights
            = await authRightManager.GetAuthRightByNamesAsync(rightNames, false, cancellationToken);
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
                Result<AuthRight, Problem> authRightAddResult = await authRightManager.CreateAuthRightAsync(
                    new() { Id = new(guidGenerator.Create()), RightName = rightName },
                    cancellationToken);

                if (authRightAddResult.IsFaulted)
                {
                    return authRightAddResult.Problem;
                }

                authRight = authRightAddResult.Value;
                logger.LogInformation("Creating new auth right: {AuthRightName}", authRight.RightName);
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
                    Result<AuthRight, Problem> authRightUpdateResult
                        = await authRightManager.UpdateAuthRightAsync(authRight, cancellationToken);

                    if (authRightUpdateResult.IsFaulted)
                    {
                        return authRightUpdateResult.Problem;
                    }

                    logger.LogInformation("Updating auth right: {AuthRightName}", authRight.RightName);
                    authRight = authRightUpdateResult.Value;
                }
            }

            resultRights.Add(authRight.RightName, authRight);
        }

        return resultRights;
    }

    public static async Task<Result<Dictionary<string, RoleRightMapResultEntry>, Problem>> MigrateRolesAsync(
        IAuthRightManager authRightManager,
        IAuthRoleManager authRoleManager,
        IGuidGenerator guidGenerator,
        ILogger logger,
        Dictionary<string, RoleRightMapEntry> map,
        IReadOnlyDictionary<string, AuthRight> rights,
        CancellationToken cancellationToken = default)
    {
        Dictionary<string, RoleRightMapResultEntry> result = new(map.Count, StringComparer.Ordinal);

        IReadOnlyList<AuthRole> roles = await authRoleManager.GetRolesAsync(cancellationToken);

        foreach (KeyValuePair<string, RoleRightMapEntry> mapEntry in map)
        {
            Result<RoleRightMapResultEntry, Problem> migrateRoleResult = await MigrateRoleAsync(
                authRightManager,
                authRoleManager,
                guidGenerator,
                logger,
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

    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification
            = "98 lines over the limit of 60; the method idempotently migrates one role from the map - create or update the role, add its missing rights, add the parent inheritances resolved against earlier entries; the three phases share the role name, the logging and the error shape, splitting would repeat them.")]
    private static async Task<Result<RoleRightMapResultEntry, Problem>> MigrateRoleAsync(
        IAuthRightManager authRightManager,
        IAuthRoleManager authRoleManager,
        IGuidGenerator guidGenerator,
        ILogger logger,
        string roleName,
        RoleRightMapEntry mapEntry,
        AuthRole? authRole,
        IReadOnlyDictionary<string, AuthRight> rights,
        Dictionary<string, RoleRightMapResultEntry> map,
        CancellationToken cancellationToken = default)
    {
        // Role itself
        bool roleExists = authRole != null;
        if (!roleExists)
        {
            authRole = new() { Id = guidGenerator.Create(), Name = roleName };
            IdentityResult authRoleCreateResult = await authRoleManager.CreateAsync(authRole);
            if (!authRoleCreateResult.Succeeded)
            {
                return new Problem
                {
                    Title = $"Could not create Role {roleName}",
                    Detail = string.Join(Environment.NewLine, authRoleCreateResult.Errors),
                };
            }

            logger.LogInformation("Creating new auth role: {AuthRoleName}", authRole.Name);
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
                IdentityResult authRoleUpdateResult = await authRoleManager.UpdateAsync(authRole);
                if (!authRoleUpdateResult.Succeeded)
                {
                    return new Problem
                    {
                        Title = $"Could not create Role {roleName}",
                        Detail = string.Join(Environment.NewLine, authRoleUpdateResult.Errors),
                    };
                }

                logger.LogInformation("Updating auth role: {AuthRoleName}", authRole.Name);
            }
        }

        // RoleRights
        List<AuthRoleRight> roleRights;
        if (mapEntry.Rights.Length > 0)
        {
            if (roleExists)
            {
                Result<IReadOnlyList<AuthRoleRight>, Problem> roleRightsResult
                    = await authRightManager.GetAuthRightsByRoleIdAsync(new(authRole.Id), cancellationToken);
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
                        Detail
                            = $"The right is missing in the provided rights dictionary. Make sure the rights dictionary contains the right '{rightName}'.",
                    };
                }

                if (roleRights.All(rr => rr.AuthRightId != authRight.Id))
                {
                    Result<AuthRoleRight, Problem> addRoleRightResult
                        = await authRightManager.AddAuthRightToAuthRoleAsync(
                            new(authRole.Id),
                            authRight.Id,
                            cancellationToken);
                    if (addRoleRightResult.IsFaulted)
                    {
                        return addRoleRightResult.Problem;
                    }

                    roleRights.Add(addRoleRightResult.Value);
                    logger.LogInformation(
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
                Result<IReadOnlyList<AuthRoleRoleRight>, Problem> roleRolesResult
                    = await authRoleManager.GetAuthRoleRoleRightByChildAsync(new(authRole.Id), cancellationToken);
                if (roleRolesResult.IsFaulted)
                {
                    return roleRolesResult.Problem;
                }

                roleRoles = roleRolesResult.Value.ToList();
            }
            else
            {
                roleRoles = new(0);
            }

            foreach (string roleRoleName in mapEntry.Roles)
            {
                if (!map.TryGetValue(roleRoleName, out RoleRightMapResultEntry? roleRightMapEntry))
                {
                    return new Problem
                    {
                        Title = $"Could not find role '{roleRoleName}'",
                        Detail
                            = $"The role is missing in the provided role dictionary. Make sure the role map contains '{roleRoleName}' and that it is defined before '{roleName}'.",
                    };
                }

                if (roleRoles.All(rr => rr.ParentRoleId != roleRightMapEntry.Role.Id))
                {
                    Result<AuthRoleRoleRight, Problem> addRoleRoleRightResult
                        = await authRoleManager.AddInheritanceAsync(
                            new(roleRightMapEntry.Role.Id),
                            new(authRole.Id),
                            cancellationToken);
                    if (addRoleRoleRightResult.IsFaulted)
                    {
                        return addRoleRoleRightResult.Problem;
                    }

                    roleRoles.Add(addRoleRoleRightResult.Value);
                    logger.LogInformation(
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

    public sealed record RoleRightMapEntry
    {
        public RoleRightMapEntry(string[] Rights, string[] Roles)
        {
            this.Rights = Rights;
            this.Roles = Roles;
        }

        public string[] Rights { get; init; }
        public string[] Roles { get; init; }

        public void Deconstruct(out string[] rights, out string[] roles)
        {
            rights = this.Rights;
            roles = this.Roles;
        }
    }

    public sealed record RoleRightMapResultEntry
    {
        public RoleRightMapResultEntry(
            AuthRole Role,
            IReadOnlyList<AuthRoleRight> RoleRights,
            IReadOnlyList<AuthRoleRoleRight> RoleRoles)
        {
            this.Role = Role;
            this.RoleRights = RoleRights;
            this.RoleRoles = RoleRoles;
        }

        public AuthRole Role { get; init; }
        public IReadOnlyList<AuthRoleRight> RoleRights { get; init; }
        public IReadOnlyList<AuthRoleRoleRight> RoleRoles { get; init; }

        public void Deconstruct(
            out AuthRole role,
            out IReadOnlyList<AuthRoleRight> roleRights,
            out IReadOnlyList<AuthRoleRoleRight> roleRoles)
        {
            role = this.Role;
            roleRights = this.RoleRights;
            roleRoles = this.RoleRoles;
        }
    }
}
