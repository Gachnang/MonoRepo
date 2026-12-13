using FluentValidation.Results;
using Gachnang.Core.Entities;
using Gachnang.Core.Extensions;
using Gachnang.Core.Identity;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Microsoft.Extensions.Logging;

namespace Gachnang.Auth.AuthRights;

internal sealed class AuthRightService : IAuthRightServicePrivate
{
    private readonly AuthRightCreateDtoValidator _authRightCreateDtoValidator;
    private readonly IAuthRightManager _authRightManager;
    private readonly AuthRightUpdateDtoValidator _authRightUpdateDtoValidator;
    private readonly IAuthenticationState _authenticationState;
    private readonly ILogger<AuthRightService> _logger;
    private readonly IAuthUnitOfWork _unitOfWork;

    public AuthRightService(
        IAuthenticationState authenticationState,
        IAuthRightManager authRightManager,
        IAuthUnitOfWork unitOfWork,
        AuthRightCreateDtoValidator authRightCreateDtoValidator,
        AuthRightUpdateDtoValidator authRightUpdateDtoValidator,
        ILogger<AuthRightService> logger)
    {
        _authenticationState = authenticationState;
        _authRightManager = authRightManager;
        _unitOfWork = unitOfWork;
        _authRightCreateDtoValidator = authRightCreateDtoValidator;
        _authRightUpdateDtoValidator = authRightUpdateDtoValidator;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<AuthRightDto>, Problem>> GetAuthRightsAsync(
        AuthRightRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRights.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        Result<PagedResult<AuthRight>, Problem> authRightsResult
            = await _authRightManager.GetAuthRightsAsync(request, cancellationToken);
        return authRightsResult.IsFaulted
            ? authRightsResult.Problem
            : authRightsResult.Value.Map(AuthRightMapper.ToDto);
    }

    /// <inheritdoc />
    public async Task<Result<AuthRightDto, Problem>> GetAuthRightByIdAsync(
        AuthRightId authRightId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRights.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        Result<AuthRight, Problem> authRightResult = await _authRightManager.GetAuthRightByIdAsync(
            authRightId,
            true,
            cancellationToken);
        if (authRightResult.IsFaulted)
        {
            return authRightResult.Problem;
        }

        AuthRight authRight = authRightResult.Value;
        return AuthRightMapper.ToDto(authRight);
    }

    /// <inheritdoc />
    public async Task<Result<AuthRightDto, Problem>> CreateAuthRightAsync(
        AuthRightCreateDto authRightCreateDto,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRights.Create,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // validation
        ValidationResult validationResult = await _authRightCreateDtoValidator.ValidateServerAsync(
            authRightCreateDto,
            this,
            cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationProblem();
        }

        // act
        AuthRight authRight = AuthRightMapper.ToEntity(authRightCreateDto);
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            Result<AuthRight, Problem> createdResult = await _authRightManager.CreateAuthRightAsync(
                authRight,
                cancellationToken);
            if (createdResult.IsFaulted)
            {
                return createdResult.Problem;
            }

            authRight = createdResult.Value;

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogInformation("AuthRight with id {AuthRightId} got created", authRight.Id.Value);
        return AuthRightMapper.ToDto(authRight);
    }

    /// <inheritdoc />
    public async Task<Result<AuthRightDto, Problem>> UpdateAuthRightAsync(
        AuthRightId authRightId,
        AuthRightUpdateDto authRightUpdateDto,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRights.Update,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // validation
        ValidationResult validationResult = await _authRightUpdateDtoValidator.ValidateServerAsync(
            authRightUpdateDto,
            authRightId,
            this,
            cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationProblem();
        }

        // load entity
        Result<AuthRight, Problem> authRightResult = await _authRightManager.GetAuthRightByIdAsync(
            authRightId,
            false,
            cancellationToken);
        if (authRightResult.IsFaulted)
        {
            return authRightResult.Problem;
        }

        AuthRight authRight = authRightResult.Value;

        // validation Concurrency Token
        if (authRight.ConcurrencyToken != authRightUpdateDto.ConcurrencyToken)
        {
            return ConcurrencyProblem.Instance;
        }

        // act
        AuthRightMapper.ApplyOnEntity(authRightUpdateDto, authRight);
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            Result<AuthRight, Problem> updatedResult
                = await _authRightManager.UpdateAuthRightAsync(authRight, cancellationToken);
            if (updatedResult.IsFaulted)
            {
                return updatedResult.Problem;
            }

            authRight = updatedResult.Value;

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogInformation("AuthRight with id {AuthRightId} got updated", authRight.Id.Value);
        return AuthRightMapper.ToDto(authRight);
    }

    /// <inheritdoc />
    public async Task<Result<AuthRightDto, Problem>> DeleteAuthRightAsync(
        AuthRightId authRightId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRights.Delete,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // load entity
        Result<AuthRight, Problem> authRightResult = await _authRightManager.GetAuthRightByIdAsync(
            authRightId,
            false,
            cancellationToken);
        if (authRightResult.IsFaulted)
        {
            return authRightResult.Problem;
        }

        AuthRight authRight = authRightResult.Value;

        // act
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            Result<AuthRight, Problem> deletedResult
                = await _authRightManager.DeleteAuthRightAsync(authRight, cancellationToken);
            if (deletedResult.IsFaulted)
            {
                return deletedResult.Problem;
            }

            authRight = deletedResult.Value;

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogInformation("AuthRight with id {AuthRightId} got deleted", authRight.Id.Value);
        return AuthRightMapper.ToDto(authRight);
    }

    /// <inheritdoc />
    public async Task<Result<bool, Problem>> ExistsAuthRightWithNameAsync(
        string rightName,
        AuthRightId? excludedRightId = null,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRights.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        Result<bool, Problem> existsResult = await _authRightManager.ExistsAuthRightWithNameAsync(
            rightName,
            excludedRightId,
            cancellationToken);
        if (existsResult.IsFaulted)
        {
            return existsResult.Problem;
        }

        return existsResult.Value;
    }

    /// <inheritdoc />
    public async Task<Result<AuthRightDto, Problem>> GetAuthRightByNameAsync(
        string rightName,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRights.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        Result<AuthRight, Problem> authRightResult = await _authRightManager.GetAuthRightByNameAsync(
            rightName,
            true,
            cancellationToken);
        return authRightResult.IsFaulted ? authRightResult.Problem : AuthRightMapper.ToDto(authRightResult.Value);
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<IHistoryEntry<AuthRightId>>, Problem>> GetAuthRightHistoryAsync(
        AuthRightId authRightId,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRights.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        return await _authRightManager.GetAuthRightHistoryAsync(authRightId, request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<long?, Problem>> GetMaxConcurrencyTokenRightsAsync(
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRights.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        Result<long?, Problem> maxConcurrencyTokenResult
            = await _authRightManager.GetMaxConcurrencyTokenRightsAsync(cancellationToken);
        if (maxConcurrencyTokenResult.IsFaulted)
        {
            return maxConcurrencyTokenResult.Problem;
        }

        return maxConcurrencyTokenResult.Value;
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlySet<string>, Problem>> GetCurrentUserRightsAsync(
        CancellationToken cancellationToken = default)
    {
        // authorization - any authenticated user can get its own rights
        if (!_authenticationState.IsAuthenticated)
        {
            return UnauthorizedProblem.Instance;
        }

        // act
        List<string> rightNames = [];
        foreach (string roleName in _authenticationState.Roles)
        {
            Result<IReadOnlyList<AuthRight>, Problem> rights
                = await _authRightManager.GetAuthRightMappingsByRoleNameAsync(roleName, cancellationToken);
            if (rights.IsFaulted)
            {
                return rights.Problem;
            }

            rightNames.AddRange(rights.Value.Select(x => x.RightName));
        }

        // the set is compared case insensitive: a caller asking for a right must not miss it on casing alone
        return rightNames
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public async Task<Result<long?, Problem>> GetMaxConcurrencyTokenCurrentUserRightsAsync(
        CancellationToken cancellationToken = default)
    {
        // authorization - any authenticated user can get its own rights
        if (!_authenticationState.IsAuthenticated)
        {
            return UnauthorizedProblem.Instance;
        }

        // act
        return await _authRightManager.GetMaxConcurrencyTokenCurrentUserRightsAsync(cancellationToken);
    }
}
