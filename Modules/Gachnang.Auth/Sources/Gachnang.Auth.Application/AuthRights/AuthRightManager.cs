using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Gachnang.Auth.AuthRoles;
using Gachnang.Core.Caching;
using Gachnang.Core.Common;
using Gachnang.Core.Entities;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;

namespace Gachnang.Auth.AuthRights;

/// <summary>Defines a manager for handling right operations in the authentication system.</summary>
internal sealed class AuthRightManager : IAuthRightManager
{
    /// <summary>Cache tag reused for all right related queries. Allows to clear all right related caches when rights change.</summary>
    private static readonly string[] CacheTagRights = [GachnangCacheTags.AuthRights];

    private readonly ILookupNormalizer _normalizer;
    private readonly IAuthUnitOfWork _unitOfWork;

    public AuthRightManager(ILookupNormalizer normalizer, IAuthUnitOfWork unitOfWork)
    {
        _normalizer = normalizer;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<Result<bool, Problem>> ExistsAuthRightWithNameAsync(
        string rightName,
        AuthRightId? excludedRightId = null,
        CancellationToken cancellationToken = default)
    {
        string normalizedRightName = _normalizer.NormalizeName(rightName);

        // a soft-deleted right keeps its name for auditing only, the name itself is free again
        return await _unitOfWork.AuthRights.GetByRightNameAsync(
                normalizedRightName,
                excludedRightId,
                cancellationToken: cancellationToken) !=
            null;
    }

    /// <inheritdoc />
    public async ValueTask<Result<AuthRight, Problem>> UpdateAuthRightAsync(
        AuthRight authRight,
        CancellationToken cancellationToken = default)
    {
        await _unitOfWork.Cache.RemoveByTagAsync(CacheTagRights, cancellationToken);
        authRight.NormalizedRightName = _normalizer.NormalizeName(authRight.RightName);

        return await _unitOfWork.AuthRights.UpdateAsync(authRight, cancellationToken);
    }

    /// <inheritdoc />
    public async ValueTask<Result<AuthRight, Problem>> CreateAuthRightAsync(
        AuthRight authRight,
        CancellationToken cancellationToken = default)
    {
        await _unitOfWork.Cache.RemoveByTagAsync(CacheTagRights, cancellationToken);
        authRight.NormalizedRightName = _normalizer.NormalizeName(authRight.RightName);
        return await _unitOfWork.AuthRights.AddAsync(authRight, cancellationToken);
    }

    /// <inheritdoc />
    public async ValueTask<Result<AuthRight, Problem>> DeleteAuthRightAsync(
        AuthRight authRight,
        CancellationToken cancellationToken = default)
    {
        await _unitOfWork.Cache.RemoveByTagAsync(CacheTagRights, cancellationToken);
        return await _unitOfWork.AuthRights.RemoveAsync(authRight, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<AuthRight, Problem>> GetAuthRightByIdAsync(
        AuthRightId authRightId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        AuthRight? foundAuthRight
            = await _unitOfWork.AuthRights.GetByIdAsync(authRightId, asNoTracking, cancellationToken);
        return foundAuthRight == null ? NotFoundProblem.Instance : foundAuthRight;
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<IHistoryEntry<AuthRightId>>, Problem>> GetAuthRightHistoryAsync(
        AuthRightId authRightId,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthRights.GetHistoriesByIdAsync(authRightId, request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<AuthRight, Problem>> GetAuthRightByNameAsync(
        string rightName,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        string normalizedRightName = _normalizer.NormalizeName(rightName);
        AuthRight? foundAuthRight = await _unitOfWork.AuthRights.GetByRightNameAsync(
            normalizedRightName,
            null,
            asNoTracking,
            cancellationToken);

        return foundAuthRight == null ? NotFoundProblem.Instance : foundAuthRight;
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AuthRight>, Problem>> GetAuthRightByNamesAsync(
        IEnumerable<string> rightNames,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<string> normalizedRightNames = rightNames
            .Select(_normalizer.NormalizeName)
            .Where(normalizedRightName => normalizedRightName != null)
            .Cast<string>()
            .ToList();

        return new(
            await _unitOfWork.AuthRights.GetByRightNamesAsync(normalizedRightNames, asNoTracking, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AuthRight>, Problem>> GetAuthRightMappingsByRoleNameAsync(
        string authRoleName,
        CancellationToken cancellationToken = default)
    {
        string normalizedRoleName = _normalizer.NormalizeName(authRoleName);
        string cacheKey = $"{nameof(Gachnang)}_{nameof(Auth)}_RightsByRoleName_{normalizedRoleName}";

        (bool cacheExists, IReadOnlyList<AuthRight>? result)
            = await _unitOfWork.Cache.TryGetValueAsync<IReadOnlyList<AuthRight>>(cacheKey, cancellationToken);

        if (cacheExists && result != null)
        {
            return new(result);
        }

        AuthRole? role = await _unitOfWork.AuthRoles.GetByRoleNameAsync(
            normalizedRoleName,
            null,
            true,
            cancellationToken);

        if (role == null)
        {
            return NotFoundProblem.Instance;
        }

        result = await _unitOfWork.AuthRoleRightMappings.GetRightsByRoleNameAsync(
            normalizedRoleName,
            true,
            cancellationToken);

        await _unitOfWork.Cache.SetAsync(cacheKey, result, tags: CacheTagRights, cancellationToken: cancellationToken);

        return new(result);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AuthRoleRight>, Problem>> GetAuthRightsByRoleIdAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default)
    {
        AuthRole? authRole
            = await _unitOfWork.AuthRoles.GetByIdWithLocalChangesAsync(authRoleId.Value, cancellationToken);
        return authRole == null
            ? NotFoundProblem.Instance
            : new Result<IReadOnlyList<AuthRoleRight>, Problem>(
                await _unitOfWork.AuthRoleRights.GetByRoleIdWithLocalChangesAsync(authRoleId.Value, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<AuthRight>, Problem>> GetAuthRightsAsync(
        AuthRightRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthRights.GetPagedListAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<AuthRoleRightComposition, Problem>> GetAuthRightCompositionsByRoleIdAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default)
    {
        AuthRole? authRole = await _unitOfWork.AuthRoles.GetByIdAsync(authRoleId.Value, true, cancellationToken);
        return authRole == null
            ? NotFoundProblem.Instance
            : new AuthRoleRightComposition
            {
                AuthRoleId = authRoleId,
                AuthRoleRights
                    = (await _unitOfWork.AuthRoleRights.GetByRoleIdAsync(authRoleId.Value, true, cancellationToken))
                    .Select(AuthRoleRightMapper.ToDto)
                    .ToList(),
                AuthRoleRoleRights
                    = await GetAuthRoleRoleRightCompositionByChildAsync(_unitOfWork, authRoleId, cancellationToken)
                        .ToListAsync(cancellationToken),
            };
    }

    /// <inheritdoc />
    public async Task<Result<long?, Problem>> GetMaxConcurrencyTokenRoleRightMappingAsync(
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.Cache.GetOrCreateAsync(
            $"{nameof(Auth)}_{nameof(AuthRightManager)}_{nameof(GetMaxConcurrencyTokenRoleRightMappingAsync)}",
            async c => await _unitOfWork.AuthRoleRoleRights.GetMaxConcurrencyTokenAsync(c),
            tags: CacheTagRights,
            cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<long?, Problem>> GetMaxConcurrencyTokenCurrentUserRightsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.Cache.GetOrCreateAsync(
            $"{nameof(Auth)}_{nameof(AuthRightManager)}_{nameof(GetMaxConcurrencyTokenCurrentUserRightsAsync)}",
            async c =>
            {
                long? mappings = await _unitOfWork.AuthRoleRoleRights.GetMaxConcurrencyTokenAsync(c);
                long? roles = await _unitOfWork.AuthUserRoles.GetMaxConcurrencyTokenAsync(c);
                return !mappings.HasValue && !roles.HasValue ? (long?)null : Math.Max(mappings ?? 0, roles ?? 0);
            },
            tags: CacheTagRights,
            cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<long?, Problem>> GetMaxConcurrencyTokenRightsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.Cache.GetOrCreateAsync(
            $"{nameof(Auth)}_{nameof(AuthRightManager)}_{nameof(GetMaxConcurrencyTokenRightsAsync)}",
            async c => await _unitOfWork.AuthRights.GetMaxConcurrencyTokenAsync(c),
            tags: CacheTagRights,
            cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<long?, Problem>> GetMaxConcurrencyTokenRoleRightsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.Cache.GetOrCreateAsync(
            $"{nameof(Auth)}_{nameof(AuthRightManager)}_{nameof(GetMaxConcurrencyTokenRoleRightsAsync)}",
            async c => await _unitOfWork.AuthRoleRights.GetMaxConcurrencyTokenAsync(c),
            tags: CacheTagRights,
            cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<AuthRoleRight, Problem>> AddAuthRightToAuthRoleAsync(
        AuthRoleId authRoleId,
        AuthRightId authRightId,
        CancellationToken cancellationToken = default)
    {
        using IDisposable deleteFilter = _unitOfWork.DatabaseFilters.SoftDelete.Disable();

        AuthRoleRight? authRoleRight = await _unitOfWork.AuthRoleRights.GetByRightIdAndRoleIdAsync(
            authRightId,
            authRoleId,
            false,
            cancellationToken);

        if (authRoleRight != null)
        {
            if (authRoleRight.IsDeleted)
            {
                authRoleRight.Undelete();
                authRoleRight = await _unitOfWork.AuthRoleRights.UpdateAsync(authRoleRight, cancellationToken);
            }
            else
            {
                return authRoleRight; // No change required
            }
        }
        else
        {
            authRoleRight = await _unitOfWork.AuthRoleRights.AddAsync(
                new() { Id = AuthRoleRightId.New(), AuthRoleId = authRoleId.Value, AuthRightId = authRightId },
                cancellationToken);
        }

        await _unitOfWork.Cache.RemoveByTagAsync(CacheTagRights, cancellationToken);
        Problem? problem = await UpdateChangedRightsOnRoleAsync(_unitOfWork, authRoleId, cancellationToken);

        return problem == null ? authRoleRight : problem;
    }

    /// <inheritdoc />
    public async Task<Result<AuthRoleRight, Problem>> RemoveAuthRightFromAuthRoleAsync(
        AuthRoleId authRoleId,
        AuthRightId authRightId,
        CancellationToken cancellationToken = default)
    {
        AuthRoleRight? authRoleRight = await _unitOfWork.AuthRoleRights.GetByRightIdAndRoleIdAsync(
            authRightId,
            authRoleId,
            false,
            cancellationToken);

        if (authRoleRight != null)
        {
            await _unitOfWork.Cache.RemoveByTagAsync(CacheTagRights, cancellationToken);
            authRoleRight = await _unitOfWork.AuthRoleRights.RemoveAsync(authRoleRight, cancellationToken);
            Problem? problem = await UpdateChangedRightsOnRoleAsync(_unitOfWork, authRoleId, cancellationToken);

            return problem == null ? authRoleRight : problem;
        }

        return NotFoundProblem.Instance;
    }

    // MA0051: Complex graph algorithm for role rights validation - local function, lookups, and set ops are all essential
    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification
            = "Implements a single correct algorithm (effective rights computation with cycle detection); splitting would break the logical flow of this business-critical code.")]
    public async Task<(List<AuthRoleRightMapping> Added, List<AuthRoleRightMapping> Removed)>
        ValidateAndUpdateAuthRightMappingsAsync(CancellationToken cancellationToken = default)
    {
        // Bulk validation & repair of all mappings.
        // Load all necessary data in as few queries as possible.
        IReadOnlyList<AuthRole> roles = await _unitOfWork.AuthRoles.GetAllAsync(
            asNoTracking: true,
            cancellationToken: cancellationToken);
        IReadOnlyList<AuthRoleRight> roleRights = await _unitOfWork.AuthRoleRights.GetAllAsync(
            asNoTracking: true,
            cancellationToken: cancellationToken);
        IReadOnlyList<AuthRoleRoleRight> roleRoleRights = await _unitOfWork.AuthRoleRoleRights.GetAllAsync(
            asNoTracking: true,
            cancellationToken: cancellationToken);
        IReadOnlyList<AuthRoleRightMapping> existingMappings
            = await _unitOfWork.AuthRoleRightMappings.GetAllAsync(
                cancellationToken: cancellationToken); // tracking (default) so we can remove

        // Build lookup dictionaries for fast access.
        Dictionary<Guid, List<AuthRightId>> directRightsLookup = new();
        foreach (AuthRoleRight rr in roleRights)
        {
            if (!directRightsLookup.TryGetValue(rr.AuthRoleId, out List<AuthRightId>? list))
            {
                list = new();
                directRightsLookup.Add(rr.AuthRoleId, list);
            }

            list.Add(rr.AuthRightId);
        }

        Dictionary<Guid, List<Guid>> parentToChildren = new();
        Dictionary<Guid, List<Guid>> childToParents = new();
        foreach (AuthRoleRoleRight rel in roleRoleRights)
        {
            if (!parentToChildren.TryGetValue(rel.ParentRoleId, out List<Guid>? cList))
            {
                cList = new();
                parentToChildren.Add(rel.ParentRoleId, cList);
            }

            cList.Add(rel.ChildRoleId);

            if (!childToParents.TryGetValue(rel.ChildRoleId, out List<Guid>? pList))
            {
                pList = new();
                childToParents.Add(rel.ChildRoleId, pList);
            }

            pList.Add(rel.ParentRoleId);
        }

        // Compute effective rights for each role
        HashSet<Guid> allRoleIds = new(roles.Select(r => r.Id));
        Dictionary<Guid, HashSet<AuthRightId>> effectiveRightsCache = new();
        HashSet<Guid> visiting = new();

        // A role on a cycle, and every role below one, has no computable effective set: repairing those would delete rights
        // they really have, so their mappings stay untouched until the hierarchy itself is fixed.
        HashSet<Guid> skipRoles = new();
        foreach (Guid candidateId in allRoleIds)
        {
            if (!ReachesSelf(candidateId))
            {
                continue;
            }

            skipRoles.Add(candidateId);

            Queue<Guid> below = new([candidateId]);
            while (below.Count > 0)
            {
                foreach (Guid childId in parentToChildren.GetValueOrDefault(below.Dequeue(), []))
                {
                    if (skipRoles.Add(childId))
                    {
                        below.Enqueue(childId);
                    }
                }
            }
        }

        bool ReachesSelf(Guid startId)
        {
            HashSet<Guid> seen = new();
            Stack<Guid> walk = new();
            walk.Push(startId);
            while (walk.Count > 0)
            {
                foreach (Guid parentId in childToParents.GetValueOrDefault(walk.Pop(), []))
                {
                    if (parentId == startId)
                    {
                        return true;
                    }

                    if (seen.Add(parentId))
                    {
                        walk.Push(parentId);
                    }
                }
            }

            return false;
        }

        HashSet<AuthRightId> ComputeEffective(Guid roleId)
        {
            if (effectiveRightsCache.TryGetValue(roleId, out HashSet<AuthRightId>? cached))
            {
                return cached;
            }

            if (!visiting.Add(roleId))
            {
                // Cycle detected - return direct rights only to break the loop; cyclic roles are excluded from the repair below.
                HashSet<AuthRightId> cycleRights = new();
                if (directRightsLookup.TryGetValue(roleId, out List<AuthRightId>? dr2))
                {
                    foreach (AuthRightId r in dr2)
                    {
                        cycleRights.Add(r);
                    }
                }

                effectiveRightsCache[roleId] = cycleRights;
                return cycleRights;
            }

            HashSet<AuthRightId> rights = new();
            if (directRightsLookup.TryGetValue(roleId, out List<AuthRightId>? dr))
            {
                foreach (AuthRightId r in dr)
                {
                    rights.Add(r);
                }
            }

            if (childToParents.TryGetValue(roleId, out List<Guid>? parents))
            {
                foreach (Guid parentId in parents)
                {
                    foreach (AuthRightId r in ComputeEffective(parentId))
                    {
                        rights.Add(r);
                    }
                }
            }

            visiting.Remove(roleId);
            effectiveRightsCache[roleId] = rights;
            return rights;
        }

        foreach (Guid roleId in allRoleIds)
        {
            _ = ComputeEffective(roleId);
        }

        // Build existing mapping lookup
        Dictionary<Guid, List<AuthRoleRightMapping>> existingMappingByRole = new();
        foreach (AuthRoleRightMapping mapping in existingMappings)
        {
            if (!existingMappingByRole.TryGetValue(mapping.AuthRoleId, out List<AuthRoleRightMapping>? list))
            {
                list = new();
                existingMappingByRole.Add(mapping.AuthRoleId, list);
            }

            list.Add(mapping);
        }

        List<AuthRoleRightMapping> toAdd = new();
        List<AuthRoleRightMapping> toRemove = new();

        foreach ((Guid roleId, HashSet<AuthRightId> target) in effectiveRightsCache)
        {
            if (skipRoles.Contains(roleId))
            {
                continue;
            }

            HashSet<AuthRightId> existing = new();
            if (existingMappingByRole.TryGetValue(roleId, out List<AuthRoleRightMapping>? mappings))
            {
                foreach (AuthRoleRightMapping m in mappings)
                {
                    existing.Add(m.AuthRightId);
                }
            }

            foreach (AuthRightId missing in target.Where(missing => !existing.Contains(missing)))
            {
                toAdd.Add(new() { AuthRoleId = roleId, AuthRightId = missing });
            }

            if (existingMappingByRole.TryGetValue(roleId, out List<AuthRoleRightMapping>? existingList))
            {
                foreach (AuthRoleRightMapping mappingToRemove in existingList.Where(mapping =>
                             !target.Contains(mapping.AuthRightId)))
                {
                    toRemove.Add(mappingToRemove);
                }
            }
        }

        if (toAdd.Count > 0)
        {
            await _unitOfWork.AuthRoleRightMappings.AddRangeAsync(toAdd, cancellationToken);
        }

        if (toRemove.Count > 0)
        {
            await _unitOfWork.AuthRoleRightMappings.RemoveRangeAsync(toRemove, cancellationToken);
        }

        await _unitOfWork.Cache.RemoveByTagAsync(CacheTagRights, cancellationToken);

        return (toAdd, toRemove);
    }

    /// <inheritdoc />
    public async Task<Problem?> UpdateChangedRightsOnRoleAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default)
    {
        await _unitOfWork.Cache.RemoveByTagAsync(CacheTagRights, cancellationToken);

        return await UpdateChangedRightsOnRoleAsync(_unitOfWork, authRoleId, cancellationToken);
    }

    private static Task<Problem?> UpdateChangedRightsOnRoleAsync(
        IAuthUnitOfWork unitOfWork,
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default)
    {
        return UpdateChangedRightsOnRoleAsync(unitOfWork, authRoleId, new(), cancellationToken);
    }

    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification
            = "Recursive method with visitedRoles tracking; the recursion and child processing must stay together for correctness.")]
    private static async Task<Problem?> UpdateChangedRightsOnRoleAsync(
        IAuthUnitOfWork unitOfWork,
        AuthRoleId authRoleId,
        HashSet<Guid> visitedRoles,
        CancellationToken cancellationToken = default)
    {
        if (!visitedRoles.Add(authRoleId.Value))
        {
            // Already processed in this update chain so we have a loop
            // TODO: Translation
            return new ValidationProblem
            {
                Detail = "Loop detected in role hierarchy.",
                Errors = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    [nameof(AuthRoleId)] = ["Loop detected in role hierarchy."],
                },
            };
        }

        // Current mappings (tracked) – includes local unsaved changes via repository helper
        List<AuthRoleRightMapping> currentMapping
            = (await unitOfWork.AuthRoleRightMappings.GetByRoleIdWithLocalChangesAsync(
                authRoleId.Value,
                cancellationToken))
            .OrderBy(x => x.AuthRightId)
            .ToList();

        // Direct rights (includes local changes)
        IReadOnlyList<AuthRoleRight> currentRights
            = await unitOfWork.AuthRoleRights.GetByRoleIdWithLocalChangesAsync(authRoleId.Value, cancellationToken);

        // Inherited parent role relations (includes local changes)
        IReadOnlyList<AuthRoleRoleRight> roleRoleRightsParents
            = await unitOfWork.AuthRoleRoleRights.GetByChildRoleIdRecursiveWithLocalChangesAsync(
                authRoleId.Value,
                cancellationToken);

        // Rights of parent roles (load all relevant parents in one call)
        IReadOnlyList<AuthRoleRight> parentRights = await unitOfWork.AuthRoleRights.GetByRoleIdWithLocalChangesAsync(
            roleRoleRightsParents.Select(r => r.ParentRoleId).ToList(),
            cancellationToken);

        List<AuthRightId> targetMapping = currentRights
            .Select(r => r.AuthRightId)
            .Concat(parentRights.Select(r => r.AuthRightId))
            .Distinct()
            .Order()
            .ToList();

        IEnumerable<AuthRightId> toAddMappings = targetMapping.Except(currentMapping.Select(m => m.AuthRightId));
        foreach (AuthRightId authRightId in toAddMappings)
        {
            await unitOfWork.AuthRoleRightMappings.AddAsync(
                new() { AuthRoleId = authRoleId.Value, AuthRightId = authRightId },
                cancellationToken);
        }

        IEnumerable<AuthRoleRightMapping> toRemoveMappings = currentMapping.ExceptBy(
            targetMapping,
            current => current.AuthRightId);
        foreach (AuthRoleRightMapping removeMapping in toRemoveMappings)
        {
            await unitOfWork.AuthRoleRightMappings.RemoveAsync(removeMapping, cancellationToken);
        }

        // Update child roles recursively – loop detection through visitedRoles
        IReadOnlyList<AuthRoleRoleRight> childrenRoles
            = await unitOfWork.AuthRoleRoleRights.GetByParentRoleIdWithLocalChangesAsync(
                authRoleId.Value,
                cancellationToken);
        foreach (AuthRoleRoleRight childRole in childrenRoles)
        {
            Problem? problem = await UpdateChangedRightsOnRoleAsync(
                unitOfWork,
                new(childRole.ChildRoleId),
                visitedRoles,
                cancellationToken);

            if (problem != null)
            {
                return problem;
            }
        }

        return null;
    }

    private static async IAsyncEnumerable<AuthRoleRoleRightComposition> GetAuthRoleRoleRightCompositionByChildAsync(
        IAuthUnitOfWork unitOfWork,
        AuthRoleId childRoleId,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        IReadOnlyList<AuthRoleRoleRight> roleRoleRights
            = await unitOfWork.AuthRoleRoleRights.GetByChildRoleIdAsync(childRoleId.Value, true, cancellationToken);

        if (roleRoleRights.Count == 0)
        {
            yield break;
        }

        foreach (AuthRoleRoleRight roleRoleRight in roleRoleRights)
        {
            AuthRoleId parentRoleId = new(roleRoleRight.ParentRoleId);
            yield return new()
            {
                Id = roleRoleRight.Id,
                ParentRoleId = parentRoleId,
                ChildRoleId = childRoleId,
                AuthRoleRights
                    = (await unitOfWork.AuthRoleRights.GetByRoleIdAsync(
                        parentRoleId.Value,
                        false,
                        cancellationToken))
                    .Select(AuthRoleRightMapper.ToDto)
                    .ToList(),
                AuthRoleRoleRights
                    = await GetAuthRoleRoleRightCompositionByChildAsync(unitOfWork, parentRoleId, cancellationToken)
                        .ToListAsync(cancellationToken),
            };
        }
    }
}
