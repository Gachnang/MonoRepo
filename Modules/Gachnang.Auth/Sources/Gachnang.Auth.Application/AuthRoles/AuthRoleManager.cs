using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Gachnang.Auth.AuthRights;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;

namespace Gachnang.Auth.AuthRoles;

internal sealed class AuthRoleManager : RoleManager<AuthRole>, IAuthRoleManager
{
    private readonly IAuthRightManager _rightManager;
    private readonly IAuthUnitOfWork _unitOfWork;

    public AuthRoleManager(
        IAuthRoleStore store,
        IEnumerable<IRoleValidator<AuthRole>> roleValidators,
        ILookupNormalizer keyNormalizer,
        IdentityErrorDescriber errors,
        ILogger<AuthRoleManager> logger,
        IAuthUnitOfWork unitOfWork,
        IAuthRightManager rightManager) : base(store, roleValidators, keyNormalizer, errors, logger)
    {
        _unitOfWork = unitOfWork;
        _rightManager = rightManager;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<AuthRole>> FindByNamesAsync(
        IReadOnlyList<string> roleNames,
        CancellationToken cancellationToken = default)
    {
        return ((IAuthRoleStore)Store).FindByNamesAsync(roleNames, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<AuthRole>> GetRolesAsync(CancellationToken cancellationToken = default)
    {
        return ((IAuthRoleStore)Store).GetRolesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<AuthRole, Problem>> GetAuthRoleByIdAsync(
        AuthRoleId authRoleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        AuthRole? role = await _unitOfWork.AuthRoles.GetByIdAsync(authRoleId.Value, asNoTracking, cancellationToken);
        return role == null ? (Result<AuthRole, Problem>)NotFoundProblem.Instance : new(role);
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<AuthRole>, Problem>> GetAuthRolesPagedAsync(
        AuthRolePrivateRequest request,
        CancellationToken cancellationToken = default)
    {
        return new(await _unitOfWork.AuthRoles.GetPagedListAsync(request, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<Result<bool, Problem>> ExistsAuthRoleWithNameAsync(
        string roleName,
        AuthRoleId? excludedRoleId = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(roleName))
        {
            return new ValidationProblem
            {
                Detail = "A role name to search for is required.",
                Errors = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    [nameof(roleName)] = ["A role name to search for is required."]
                }
            };
        }

        // a soft-deleted role keeps its name for auditing only, the name itself is free again
        return await _unitOfWork.AuthRoles.GetByRoleNameAsync(
                   NormalizeKey(roleName) ?? string.Empty,
                   excludedRoleId?.Value,
                   cancellationToken: cancellationToken) !=
               null;
    }

    /// <inheritdoc />
    public async Task<Result<AuthRoleTranslation, Problem>> AddAuthRoleTranslationAsync(
        AuthRoleTranslation authRoleTranslation,
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthRoleTranslations.AddAsync(authRoleTranslation, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<AuthRoleTranslation, Problem>> UpdateAuthRoleTranslationAsync(
        AuthRoleTranslation authRoleTranslation,
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthRoleTranslations.UpdateAsync(authRoleTranslation, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<AuthRoleTranslation, Problem>> RemoveAuthRoleTranslationAsync(
        AuthRoleTranslation authRoleTranslation,
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthRoleTranslations.RemoveAsync(authRoleTranslation, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<AuthRoleTranslation, Problem>> GetAuthRoleTranslationByIdAsync(
        AuthRoleId authRoleId,
        AuthRoleTranslationId authRoleTranslationId,
        CancellationToken cancellationToken = default)
    {
        AuthRoleTranslation? translation = await _unitOfWork.AuthRoleTranslations.GetByRoleIdAndTranslationIdAsync(
            authRoleId.Value,
            authRoleTranslationId,
            false,
            cancellationToken);
        return translation == null ? (Result<AuthRoleTranslation, Problem>)NotFoundProblem.Instance : new(translation);
    }

    /// <inheritdoc />
    public async ValueTask<Result<AuthRoleRoleRight, Problem>> AddInheritanceAsync(
        AuthRoleId parentRoleId,
        AuthRoleId childRoleId,
        CancellationToken cancellationToken = default)
    {
        // the hierarchy has to stay acyclic: a parent that is reached from the child again would make the child its own ancestor
        if (parentRoleId == childRoleId ||
            (await GetAuthRoleRoleRightsByChildRecursiveAsync(parentRoleId, cancellationToken)).Any(relation =>
                relation.ParentRoleId == childRoleId.Value))
        {
            return new ValidationProblem
            {
                Detail = "Loop detected in role hierarchy.",
                Errors = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    [nameof(AuthRoleRoleRightDto)] = ["Loop detected in role hierarchy."]
                }
            };
        }

        // the pair stays unique across soft-deletes, so only this lookup may see deleted relations - the right sync
        // below has to run against the live graph or it would materialize rights of deleted edges
        AuthRoleRoleRight? relation;
        using (_unitOfWork.DatabaseFilters.SoftDelete.Disable())
        {
            relation = await _unitOfWork.AuthRoleRoleRights.GetByParentRoleIdAndChildRoleIdAsync(
                parentRoleId.Value,
                childRoleId.Value,
                false,
                cancellationToken);
        }

        if (relation == null)
        {
            AuthRoleRoleRight added = await _unitOfWork.AuthRoleRoleRights.AddAsync(
                new() { ParentRoleId = parentRoleId.Value, ChildRoleId = childRoleId.Value },
                cancellationToken);

            return await SyncInheritedRightsAsync(childRoleId, cancellationToken) ??
                   (Result<AuthRoleRoleRight, Problem>)added;
        }

        if (!relation.IsDeleted)
        {
            // already inherited, no change required
            return relation;
        }

        relation.Undelete();
        AuthRoleRoleRight updated = await _unitOfWork.AuthRoleRoleRights.UpdateAsync(relation, cancellationToken);

        return await SyncInheritedRightsAsync(childRoleId, cancellationToken) ??
               (Result<AuthRoleRoleRight, Problem>)updated;
    }

    /// <inheritdoc />
    public async ValueTask<Result<AuthRoleRoleRight?, Problem>> RemoveInheritanceAsync(
        AuthRoleId parentRoleId,
        AuthRoleId childRoleId,
        CancellationToken cancellationToken = default)
    {
        AuthRoleRoleRight? relation = await _unitOfWork.AuthRoleRoleRights.GetByParentRoleIdAndChildRoleIdAsync(
            parentRoleId.Value,
            childRoleId.Value,
            false,
            cancellationToken);

        if (relation == null)
        {
            return NotFoundProblem.Instance;
        }

        AuthRoleRoleRight removed = await _unitOfWork.AuthRoleRoleRights.RemoveAsync(relation, cancellationToken);

        return await SyncInheritedRightsAsync(childRoleId, cancellationToken) ??
               (Result<AuthRoleRoleRight?, Problem>)removed;
    }

    /// <inheritdoc />
    public async Task<Result<AuthRoleRoleRight?, Problem>> GetInheritanceByParentAndChildAsync(
        AuthRoleId parentRoleId,
        AuthRoleId childRoleId,
        CancellationToken cancellationToken = default)
    {
        AuthRoleRoleRight? result = await _unitOfWork.AuthRoleRoleRights.GetByParentRoleIdAndChildRoleIdAsync(
            parentRoleId.Value,
            childRoleId.Value,
            true,
            cancellationToken);

        return result == null ? (Result<AuthRoleRoleRight?, Problem>)NotFoundProblem.Instance : new(result);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AuthRoleRoleRight>, Problem>> GetAuthRoleRoleRightByParentAsync(
        AuthRoleId parentRoleId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<AuthRoleRoleRight> relations =
            await _unitOfWork.AuthRoleRoleRights.GetByParentRoleIdAsync(parentRoleId.Value, true, cancellationToken);

        return new(relations);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AuthRoleRoleRight>, Problem>> GetAuthRoleRoleRightByChildAsync(
        AuthRoleId childRoleId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<AuthRoleRoleRight> relations =
            await _unitOfWork.AuthRoleRoleRights.GetByChildRoleIdAsync(childRoleId.Value, true, cancellationToken);

        return new(relations);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRoleRoleRight>> GetAuthRoleRoleRightsByChildRecursiveAsync(
        AuthRoleId childRoleId,
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthRoleRoleRights.GetByChildRoleIdRecursiveWithLocalChangesAsync(
            childRoleId.Value,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<long?, Problem>> GetMaxConcurrencyTokenRolesAsync(
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthRoles.GetMaxConcurrencyTokenAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<long?, Problem>> GetMaxConcurrencyTokenRoleRoleRightsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthRoleRoleRights.GetMaxConcurrencyTokenAsync(cancellationToken);
    }

    /// <summary>
    ///     Keeps the materialized right mappings in sync with an inheritance change and invalidates the cached rights, so
    ///     no caller - service or migrator - has to remember to do it itself.
    /// </summary>
    private async Task<Problem?> SyncInheritedRightsAsync(AuthRoleId childRoleId, CancellationToken cancellationToken)
    {
        return await _rightManager.UpdateChangedRightsOnRoleAsync(childRoleId, cancellationToken);
    }
}
