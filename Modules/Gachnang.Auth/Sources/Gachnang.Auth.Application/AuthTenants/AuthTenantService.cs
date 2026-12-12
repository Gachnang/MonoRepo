using FluentValidation.Results;
using Gachnang.Core.Extensions;
using Gachnang.Core.Identity;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Types;
using Microsoft.Extensions.Logging;

namespace Gachnang.Auth.AuthTenants;

internal sealed class AuthTenantService : IAuthTenantServicePrivate
{
    private readonly AuthTenantCreateDtoValidator _authTenantCreateDtoValidator;
    private readonly IAuthTenantManager _authTenantManager;
    private readonly AuthTenantUpdateDtoValidator _authTenantUpdateDtoValidator;
    private readonly IAuthenticationState _authenticationState;
    private readonly ILogger<AuthTenantService> _logger;
    private readonly IAuthUnitOfWork _unitOfWork;

    public AuthTenantService(
        IAuthenticationState authenticationState,
        IAuthTenantManager authTenantManager,
        IAuthUnitOfWork unitOfWork,
        AuthTenantCreateDtoValidator authTenantCreateDtoValidator,
        AuthTenantUpdateDtoValidator authTenantUpdateDtoValidator,
        ILogger<AuthTenantService> logger)
    {
        _authenticationState = authenticationState;
        _authTenantManager = authTenantManager;
        _unitOfWork = unitOfWork;
        _authTenantCreateDtoValidator = authTenantCreateDtoValidator;
        _authTenantUpdateDtoValidator = authTenantUpdateDtoValidator;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<AuthTenantDto, Problem>> CreateTenantAsync(
        AuthTenantCreateDto authTenantUpdateDto,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthTenants.Create,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // validation
        ValidationResult validationResult = await _authTenantCreateDtoValidator.ValidateServerAsync(
            authTenantUpdateDto,
            this,
            cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationProblem();
        }

        // act
        AuthTenant tenant = AuthTenantMapper.ToEntity(authTenantUpdateDto);
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            tenant = await _authTenantManager.CreateTenantAsync(tenant, cancellationToken);
            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogDebug("AuthTenant with id {AuthTenantId} got created", tenant.Id.Value);
        return AuthTenantMapper.ToDto(tenant);
    }

    /// <inheritdoc />
    public async Task<Result<AuthTenantDto, Problem>> UpdateTenantAsync(
        TenantId tenantId,
        AuthTenantUpdateDto authTenantUpdateDto,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthTenants.Update,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // validation
        ValidationResult validationResult = await _authTenantUpdateDtoValidator.ValidateServerAsync(
            authTenantUpdateDto,
            tenantId,
            this,
            cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationProblem();
        }

        // load tenant
        AuthTenant? tenant
            = await _authTenantManager.GetTenantByIdAsync(tenantId, cancellationToken: cancellationToken);
        if (tenant == null)
        {
            return NotFoundProblem.Instance;
        }

        // validation Concurrency Token
        if (tenant.ConcurrencyToken != authTenantUpdateDto.ConcurrencyToken)
        {
            return ConcurrencyProblem.Instance;
        }

        // act
        AuthTenantMapper.ApplyOnEntity(authTenantUpdateDto, tenant);
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            AuthTenant? updated = await _authTenantManager.UpdateTenantAsync(tenant, cancellationToken);
            if (updated == null)
            {
                return NotFoundProblem.Instance;
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogDebug("AuthTenant with id {AuthTenantId} got updated", tenant.Id.Value);
        return AuthTenantMapper.ToDto(tenant);
    }

    /// <inheritdoc />
    public async Task<Result<AuthTenantDto, Problem>> DeleteTenantAsync(
        TenantId tenantId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthTenants.Delete,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // load tenant
        AuthTenant? tenant
            = await _authTenantManager.GetTenantByIdAsync(tenantId, cancellationToken: cancellationToken);
        if (tenant == null)
        {
            return NotFoundProblem.Instance;
        }

        // act
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            AuthTenant? deleted = await _authTenantManager.DeleteTenantAsync(tenant, cancellationToken);
            if (deleted == null)
            {
                return NotFoundProblem.Instance;
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogDebug("AuthTenant with id {AuthTenantId} got deleted", tenant.Id.Value);
        return AuthTenantMapper.ToDto(tenant);
    }

    /// <inheritdoc />
    public async Task<Result<AuthTenantDto, Problem>> GetTenantByIdAsync(
        TenantId tenantId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthTenants.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        AuthTenant? tenant = await _authTenantManager.GetTenantByIdAsync(tenantId, true, cancellationToken);
        return tenant == null ? NotFoundProblem.Instance : AuthTenantMapper.ToDto(tenant);
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<AuthTenantDto>, Problem>> GetTenantsAsync(
        AuthTenantRequest request,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthTenants.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        PagedResult<AuthTenant> tenants = await _authTenantManager.GetPagedTenantsAsync(request, cancellationToken);
        return tenants.Map(AuthTenantMapper.ToDto);
    }

    /// <inheritdoc />
    public async Task<Result<bool, Problem>> ExistsTenantWithNameAsync(
        string tenantName,
        TenantId? excludedTenantId = null,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthTenants.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        return await _authTenantManager.ExistsTenantWithNameAsync(tenantName, excludedTenantId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<AuthTenantDto, Problem>> GetCurrentTenantAsync(
        CancellationToken cancellationToken = default)
    {
        // authorization - any authenticated user resolves to its own current tenant
        if (!_authenticationState.IsAuthenticated || _authenticationState.TenantId == null)
        {
            return UnauthorizedProblem.Instance;
        }

        // act
        AuthTenant? tenant = await _authTenantManager.GetTenantByIdAsync(
            _authenticationState.TenantId.Value,
            true,
            cancellationToken);
        return tenant == null ? NotFoundProblem.Instance : AuthTenantMapper.ToDto(tenant);
    }
}
