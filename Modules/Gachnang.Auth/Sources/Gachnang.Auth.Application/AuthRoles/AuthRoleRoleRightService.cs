using System.Diagnostics.CodeAnalysis;
using Gachnang.Auth.AuthRights;
using Gachnang.Core.Identity;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Microsoft.Extensions.Logging;

namespace Gachnang.Auth.AuthRoles;

internal sealed class AuthRoleRoleRightService : IAuthRoleRoleRightServicePrivate
{
    private readonly IAuthRightManager _authRightManager;
    private readonly IAuthRoleManager _authRoleManager;
    private readonly IAuthenticationState _authenticationState;
    private readonly ILogger<AuthRoleRoleRightService> _logger;
    private readonly IAuthUnitOfWork _unitOfWork;

    public AuthRoleRoleRightService(
        IAuthenticationState authenticationState,
        IAuthRoleManager authRoleManager,
        IAuthRightManager authRightManager,
        IAuthUnitOfWork unitOfWork,
        ILogger<AuthRoleRoleRightService> logger)
    {
        _authenticationState = authenticationState;
        _authRoleManager = authRoleManager;
        _authRightManager = authRightManager;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    /// <inheritdoc />
    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification
            = "48 lines over the limit of 60; the standard service flow (right check, parent and child validation, role-hierarchy loop detection, inheritance plus materialized-right sync in one UoW) is linear; extracting the two similar validation blocks would hide the flow behind helper calls.")]
    public async Task<Result<AuthRoleRoleRightDto, Problem>> AddAuthRoleRoleRightAsync(
        AuthRoleId parentAuthRoleId,
        AuthRoleId childAuthRoleId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoleRoleRights.Create,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // validate
        Result<AuthRole, Problem> parentResult = await _authRoleManager.GetAuthRoleByIdAsync(
            parentAuthRoleId,
            true,
            cancellationToken);
        if (parentResult.IsFaulted)
        {
            if (parentResult.Problem is NotFoundProblem)
            {
                // TODO: Translation
                return new ValidationProblem
                {
                    Detail = "Parent AuthRole with given id could not be found.",
                    Errors = new Dictionary<string, string[]>(StringComparer.Ordinal)
                    {
                        [nameof(parentAuthRoleId)] = ["Parent AuthRole with given id could not be found."],
                    },
                };
            }

            return parentResult.Problem;
        }

        Result<AuthRole, Problem> childResult = await _authRoleManager.GetAuthRoleByIdAsync(
            childAuthRoleId,
            true,
            cancellationToken);
        if (childResult.IsFaulted)
        {
            if (childResult.Problem is NotFoundProblem)
            {
                // TODO: Translation
                return new ValidationProblem
                {
                    Detail = "Child AuthRole with given id could not be found.",
                    Errors = new Dictionary<string, string[]>(StringComparer.Ordinal)
                    {
                        [nameof(childAuthRoleId)] = ["Child AuthRole with given id could not be found."],
                    },
                };
            }

            return childResult.Problem;
        }

        // validate that the new relation does not create a loop in the role hierarchy:
        // walking up from the parent must not reach the child (it would become its own ancestor)
        bool wouldCreateLoop = parentAuthRoleId == childAuthRoleId ||
            (await _authRoleManager.GetAuthRoleRoleRightsByChildRecursiveAsync(parentAuthRoleId, cancellationToken))
            .Any(r => r.ParentRoleId == childAuthRoleId.Value);

        if (wouldCreateLoop)
        {
            // TODO: Translation
            return new ValidationProblem
            {
                Detail = "Loop detected in role hierarchy.",
                Errors = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    [nameof(AuthRoleRoleRightDto)] = ["Loop detected in role hierarchy."],
                },
            };
        }

        // act
        AuthRoleRoleRight authRoleRoleRight;

        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            Result<AuthRoleRoleRight, Problem> addResult = await _authRoleManager.AddInheritanceAsync(
                parentAuthRoleId,
                childAuthRoleId,
                cancellationToken);

            if (addResult.IsFaulted)
            {
                return addResult.Problem;
            }

            authRoleRoleRight = addResult.Value;

            // sync the materialized right mappings of the child role with its new inheritance
            Problem? mappingProblem
                = await _authRightManager.UpdateChangedRightsOnRoleAsync(childAuthRoleId, cancellationToken);
            if (mappingProblem != null)
            {
                return mappingProblem;
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogDebug(
            "Parent AuthRole with id {ParentAuthRoleId} got assigned a child AuthRole with id {ChildAuthRoleId}",
            parentAuthRoleId.Value,
            childAuthRoleId.Value);

        return AuthRoleRoleRightMapper.ToDto(authRoleRoleRight);
    }

    /// <inheritdoc />
    public async Task<Result<AuthRoleRoleRightDto, Problem>> DeleteAuthRoleRoleRightAsync(
        AuthRoleId parentAuthRoleId,
        AuthRoleId childAuthRoleId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoleRoleRights.Delete,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        AuthRoleRoleRight? authRoleRoleRight;

        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            Result<AuthRoleRoleRight?, Problem> removeResult = await _authRoleManager.RemoveInheritanceAsync(
                parentAuthRoleId,
                childAuthRoleId,
                cancellationToken);

            if (removeResult.IsFaulted)
            {
                return removeResult.Problem;
            }

            authRoleRoleRight = removeResult.Value;
            if (authRoleRoleRight == null)
            {
                return NotFoundProblem.Instance;
            }

            // sync the materialized right mappings of the child role with its reduced inheritance
            Problem? mappingProblem
                = await _authRightManager.UpdateChangedRightsOnRoleAsync(childAuthRoleId, cancellationToken);
            if (mappingProblem != null)
            {
                return mappingProblem;
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogDebug(
            "Parent AuthRole with id {ParentAuthRoleId} got removed a child AuthRole with id {ChildAuthRoleId}",
            parentAuthRoleId.Value,
            childAuthRoleId.Value);

        return AuthRoleRoleRightMapper.ToDto(authRoleRoleRight);
    }

    /// <inheritdoc />
    public async Task<Result<AuthRoleRoleRightDto, Problem>> GetAuthRoleRoleRightAsync(
        AuthRoleId parentAuthRoleId,
        AuthRoleId childAuthRoleId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoleRoleRights.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        Result<AuthRoleRoleRight?, Problem> result
            = await _authRoleManager.GetInheritanceByParentAndChildAsync(
                parentAuthRoleId,
                childAuthRoleId,
                cancellationToken);

        return result.IsFaulted || result.Value == null
            ? NotFoundProblem.Instance
            : AuthRoleRoleRightMapper.ToDto(result.Value);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AuthRoleRoleRightDto>, Problem>> GetAuthRoleRoleRightByParentAsync(
        AuthRoleId parentAuthRoleId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoleRoleRights.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // validate parent exists
        Result<AuthRole, Problem> parentResult = await _authRoleManager.GetAuthRoleByIdAsync(
            parentAuthRoleId,
            true,
            cancellationToken);
        if (parentResult.IsFaulted)
        {
            if (parentResult.Problem is NotFoundProblem)
            {
                // TODO: Translation
                return new ValidationProblem
                {
                    Detail = "Parent AuthRole with given id could not be found.",
                    Errors = new Dictionary<string, string[]>(StringComparer.Ordinal)
                    {
                        [nameof(parentAuthRoleId)] = ["Parent AuthRole with given id could not be found."],
                    },
                };
            }

            return parentResult.Problem;
        }

        // act
        Result<IReadOnlyList<AuthRoleRoleRight>, Problem> relationsResult
            = await _authRoleManager.GetAuthRoleRoleRightByParentAsync(parentAuthRoleId, cancellationToken);

        return relationsResult.IsFaulted
            ? relationsResult.Problem
            : relationsResult.Value.Select(AuthRoleRoleRightMapper.ToDto).ToList();
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AuthRoleRoleRightDto>, Problem>> GetAuthRoleRoleRightByChildAsync(
        AuthRoleId childAuthRoleId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoleRoleRights.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // validate child exists
        Result<AuthRole, Problem> childResult = await _authRoleManager.GetAuthRoleByIdAsync(
            childAuthRoleId,
            true,
            cancellationToken);
        if (childResult.IsFaulted)
        {
            if (childResult.Problem is NotFoundProblem)
            {
                // TODO: Translation
                return new ValidationProblem
                {
                    Detail = "Child AuthRole with given id could not be found.",
                    Errors = new Dictionary<string, string[]>(StringComparer.Ordinal)
                    {
                        [nameof(childAuthRoleId)] = ["Child AuthRole with given id could not be found."],
                    },
                };
            }

            return childResult.Problem;
        }

        // act
        Result<IReadOnlyList<AuthRoleRoleRight>, Problem> relationsResult
            = await _authRoleManager.GetAuthRoleRoleRightByChildAsync(childAuthRoleId, cancellationToken);

        return relationsResult.IsFaulted
            ? relationsResult.Problem
            : relationsResult.Value.Select(AuthRoleRoleRightMapper.ToDto).ToList();
    }

    /// <inheritdoc />
    public async Task<Result<long?, Problem>> GetMaxConcurrencyTokenRoleRoleRightsAsync(
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoleRoleRights.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        return await _authRoleManager.GetMaxConcurrencyTokenRoleRoleRightsAsync(cancellationToken);
    }
}
