using System.Diagnostics.CodeAnalysis;
using Gachnang.Auth.AuthRights;
using Gachnang.Core.Identity;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Microsoft.Extensions.Logging;

namespace Gachnang.Auth.AuthRoles;

internal sealed class AuthRoleRightService : IAuthRoleRightServicePrivate
{
    private readonly IAuthRightManager _authRightManager;
    private readonly IAuthRoleManager _authRoleManager;
    private readonly IAuthenticationState _authenticationState;
    private readonly ILogger<AuthRoleRightService> _logger;
    private readonly IAuthUnitOfWork _unitOfWork;

    public AuthRoleRightService(
        IAuthenticationState authenticationState,
        IAuthUnitOfWork unitOfWork,
        IAuthRightManager authRightManager,
        IAuthRoleManager authRoleManager,
        ILogger<AuthRoleRightService> logger)
    {
        _authenticationState = authenticationState;
        _unitOfWork = unitOfWork;
        _authRightManager = authRightManager;
        _authRoleManager = authRoleManager;
        _logger = logger;
    }

    /// <inheritdoc />
    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification
            = "17 lines over the limit of 60; the standard service flow (authorize, validate that the role and the right exist with the NotFoundProblem-to-ValidationProblem mapping, add the mapping in one UoW, log, map) for one relation.")]
    public async Task<Result<AuthRoleRightDto, Problem>> AddAuthRightToAuthRoleAsync(
        AuthRoleId authRoleId,
        AuthRightId authRightId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoleRights.Create,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // validate
        Result<AuthRole, Problem> roleResult = await _authRoleManager.GetAuthRoleByIdAsync(
            authRoleId,
            false,
            cancellationToken);
        if (roleResult.IsFaulted)
        {
            if (roleResult.Problem is NotFoundProblem)
            {
                // TODO: Translation
                return new ValidationProblem
                {
                    Detail = "AuthRole with given id could not be found.",
                    Errors = new Dictionary<string, string[]>(StringComparer.Ordinal)
                    {
                        [nameof(authRightId)] = ["AuthRole with given id could not be found."],
                    },
                };
            }

            return roleResult.Problem;
        }

        Result<AuthRight, Problem> rightResult = await _authRightManager.GetAuthRightByIdAsync(
            authRightId,
            true,
            cancellationToken);
        if (rightResult.IsFaulted)
        {
            if (rightResult.Problem is NotFoundProblem)
            {
                // TODO: Translation
                return new ValidationProblem
                {
                    Detail = "AuthRight with given id could not be found.",
                    Errors = new Dictionary<string, string[]>(StringComparer.Ordinal)
                    {
                        [nameof(authRightId)] = ["AuthRight with given id could not be found."],
                    },
                };
            }

            return rightResult.Problem;
        }

        // act
        AuthRoleRight authRoleRight;
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            Result<AuthRoleRight, Problem> addResult
                = await _authRightManager.AddAuthRightToAuthRoleAsync(authRoleId, authRightId, cancellationToken);

            if (addResult.IsFaulted)
            {
                return addResult.Problem;
            }

            authRoleRight = addResult.Value;

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogDebug(
            "AuthRight with id {AuthRightId} got assigned to AuthRole with id {AuthRoleId}",
            authRightId.Value,
            authRoleId.Value);
        return AuthRoleRightMapper.ToDto(authRoleRight);
    }

    /// <inheritdoc />
    public async Task<Result<AuthRoleRightDto, Problem>> RemoveAuthRightFromAuthRoleAsync(
        AuthRoleId authRoleId,
        AuthRightId authRightId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoleRights.Delete,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        AuthRoleRight authRoleRight;

        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            Result<AuthRoleRight, Problem> removeResult
                = await _authRightManager.RemoveAuthRightFromAuthRoleAsync(authRoleId, authRightId, cancellationToken);

            if (removeResult.IsFaulted)
            {
                return removeResult.Problem;
            }

            authRoleRight = removeResult.Value;

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogDebug(
            "AuthRight with id {AuthRightId} got removed from AuthRole with id {AuthRoleId}",
            authRightId.Value,
            authRoleId.Value);
        return AuthRoleRightMapper.ToDto(authRoleRight);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AuthRoleRightDto>, Problem>> GetAuthRightsByRoleIdAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoleRights.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        Result<IReadOnlyList<AuthRoleRight>, Problem> rightsResult
            = await _authRightManager.GetAuthRightsByRoleIdAsync(authRoleId, cancellationToken);

        return rightsResult.IsFaulted
            ? rightsResult.Problem
            : rightsResult.Value.Select(AuthRoleRightMapper.ToDto).ToList();
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyDictionary<string, IReadOnlyList<AuthRightDto>>, Problem>>
        GetAuthRightMappingsByRoleNamesAsync(string[] authRoleNames, CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoleRights.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        Dictionary<string, IReadOnlyList<AuthRightDto>> result = new(
            authRoleNames.Length,
            StringComparer.OrdinalIgnoreCase);

        foreach (string authRoleName in authRoleNames)
        {
            Result<IReadOnlyList<AuthRight>, Problem> mappings
                = await _authRightManager.GetAuthRightMappingsByRoleNameAsync(authRoleName, cancellationToken);

            // a non-existent role name resolves to an empty list; any other failure is propagated instead of being
            // silently swallowed into an empty right list
            if (mappings.IsFaulted && mappings.Problem is not NotFoundProblem)
            {
                return mappings.Problem;
            }

            result[authRoleName] = mappings.IsFaulted ? [] : mappings.Value.Select(AuthRightMapper.ToDto).ToList();
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AuthRightDto>, Problem>> GetAuthRightMappingsByRoleNameAsync(
        string authRoleName,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoleRights.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act — uses manager for inheritance-aware resolved mappings
        Result<IReadOnlyList<AuthRight>, Problem> mappings
            = await _authRightManager.GetAuthRightMappingsByRoleNameAsync(authRoleName, cancellationToken);

        if (mappings.IsFaulted)
        {
            return mappings.Problem;
        }

        return mappings.Value.Select(AuthRightMapper.ToDto).ToList();
    }

    /// <inheritdoc />
    public async Task<Result<AuthRoleRightComposition, Problem>> GetAuthRightCompositionsByRoleIdAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoleRights.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act — uses AuthRightManager because composition logic involves role-role-rights traversal
        Result<AuthRoleRightComposition, Problem> composition
            = await _authRightManager.GetAuthRightCompositionsByRoleIdAsync(authRoleId, cancellationToken);

        return composition.IsFaulted ? composition.Problem : composition.Value;
    }

    /// <inheritdoc />
    public async Task<Result<long?, Problem>> GetMaxConcurrencyTokenRoleRightMappingAsync(
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoleRights.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        return await _authRightManager.GetMaxConcurrencyTokenRoleRightMappingAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<long?, Problem>> GetMaxConcurrencyTokenRoleRightsAsync(
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoleRights.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        return await _authRightManager.GetMaxConcurrencyTokenRoleRightsAsync(cancellationToken);
    }
}
