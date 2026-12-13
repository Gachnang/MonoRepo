using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;
using FluentValidation.Results;
using Gachnang.Auth.AuthUsers;
using Gachnang.Core.Extensions;
using Gachnang.Core.Identity;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using ILookupNormalizer = Gachnang.Core.Common.ILookupNormalizer;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Defines a service for managing authentication roles.
///     <para>Wraps identity relevant methods around <see cref="IAuthRoleManager" />.</para>
/// </summary>
internal sealed class AuthRoleService : IAuthRoleServicePrivate
{
    private readonly AuthRoleCreateDtoValidator _authRoleCreateDtoValidator;
    private readonly IAuthRoleManager _authRoleManager;
    private readonly AuthRoleTranslationCreateDtoValidator _authRoleTranslationCreateDtoValidator;
    private readonly AuthRoleTranslationUpdateDtoValidator _authRoleTranslationUpdateDtoValidator;
    private readonly AuthRoleUpdateDtoValidator _authRoleUpdateDtoValidator;
    private readonly IAuthenticationState _authenticationState;
    private readonly ClaimDtoValidator _claimDtoValidator;
    private readonly ILogger<AuthRoleService> _logger;
    private readonly ILookupNormalizer _lookupNormalizer;
    private readonly IAuthUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the <see cref="AuthRoleService" /> class.</summary>
    public AuthRoleService(
        IAuthenticationState authenticationState,
        IAuthUnitOfWork unitOfWork,
        IAuthRoleManager authRoleManager,
        AuthRoleCreateDtoValidator authRoleCreateDtoValidator,
        AuthRoleUpdateDtoValidator authRoleUpdateDtoValidator,
        AuthRoleTranslationCreateDtoValidator authRoleTranslationCreateDtoValidator,
        AuthRoleTranslationUpdateDtoValidator authRoleTranslationUpdateDtoValidator,
        ClaimDtoValidator claimDtoValidator,
        ILookupNormalizer lookupNormalizer,
        ILogger<AuthRoleService> logger)
    {
        _authenticationState = authenticationState;
        _unitOfWork = unitOfWork;
        _authRoleManager = authRoleManager;
        _authRoleCreateDtoValidator = authRoleCreateDtoValidator;
        _authRoleUpdateDtoValidator = authRoleUpdateDtoValidator;
        _authRoleTranslationCreateDtoValidator = authRoleTranslationCreateDtoValidator;
        _authRoleTranslationUpdateDtoValidator = authRoleTranslationUpdateDtoValidator;
        _claimDtoValidator = claimDtoValidator;
        _lookupNormalizer = lookupNormalizer;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<long?, Problem>> GetMaxConcurrencyTokenRolesAsync(
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPublic.AuthRoles.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        return await _authRoleManager.GetMaxConcurrencyTokenRolesAsync(cancellationToken);
    }

    /// <inheritdoc />
    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification
            = "Only 1 line over the limit of 60; the standard service boilerplate (authorize, validate, load, concurrency-token check, act in UoW, log, map) that the convention keeps in one method.")]
    public async Task<Result<AuthRoleDto, Problem>> UpdateAuthRoleAsync(
        AuthRoleId authRoleId,
        AuthRoleUpdateDto authRoleUpdateDto,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoles.Update,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // validation
        ValidationResult validationResult = await _authRoleUpdateDtoValidator.ValidateServerAsync(
            authRoleUpdateDto,
            authRoleId,
            this,
            cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationProblem();
        }

        // load role
        Result<AuthRole, Problem> roleResult = await _authRoleManager.GetAuthRoleByIdAsync(
            authRoleId,
            false,
            cancellationToken);
        if (roleResult.IsFaulted)
        {
            return roleResult.Problem;
        }

        AuthRole role = roleResult.Value;

        // validation Concurrency Token
        if (role.ConcurrencyToken != authRoleUpdateDto.ConcurrencyToken)
        {
            return ConcurrencyProblem.Instance;
        }

        // act
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            AuthRoleMapper.ApplyOnEntity(authRoleUpdateDto, role);
            role.NormalizedName = _lookupNormalizer.NormalizeName(role.Name);

            // update through manager to ensure identities rules are applied
            IdentityResult updateResult = await _authRoleManager.UpdateAsync(role);
            if (!updateResult.Succeeded)
            {
                return new Problem
                {
                    Title = "Could not update the role",
                    Detail = string.Join("; ", updateResult.Errors.Select(e => e.Description)),
                };
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogDebug("AuthRole with id {AuthRoleId} got updated", role.Id);
        return AuthRoleMapper.ToDto(role);
    }

    /// <inheritdoc />
    public async Task<Result<AuthRoleDto, Problem>> CreateAuthRoleAsync(
        AuthRoleCreateDto authRoleCreateDto,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoles.Create,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // validation
        ValidationResult validationResult
            = await _authRoleCreateDtoValidator.ValidateServerAsync(authRoleCreateDto, this, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationProblem();
        }

        // act
        AuthRole role = AuthRoleMapper.ToEntity(authRoleCreateDto);
        role.NormalizedName = _lookupNormalizer.NormalizeName(role.Name);

        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            // update through manager to ensure identities rules are applied
            IdentityResult createResult = await _authRoleManager.CreateAsync(role);
            if (!createResult.Succeeded)
            {
                return new Problem
                {
                    Title = "Could not create the role",
                    Detail = string.Join("; ", createResult.Errors.Select(e => e.Description)),
                };
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogDebug("AuthRole with id {AuthRoleId} got created", role.Id);
        return AuthRoleMapper.ToDto(role);
    }

    /// <inheritdoc />
    public async Task<Result<AuthRoleDto, Problem>> DeleteAuthRoleAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoles.Delete,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // load role
        Result<AuthRole, Problem> roleResult = await _authRoleManager.GetAuthRoleByIdAsync(
            authRoleId,
            false,
            cancellationToken);
        if (roleResult.IsFaulted)
        {
            return roleResult.Problem;
        }

        AuthRole role = roleResult.Value;

        // act
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            // update through manager to ensure identities rules are applied
            IdentityResult deleteResult = await _authRoleManager.DeleteAsync(role);
            if (!deleteResult.Succeeded)
            {
                return new Problem
                {
                    Title = "Could not delete the role",
                    Detail = string.Join("; ", deleteResult.Errors.Select(e => e.Description)),
                };
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogDebug("AuthRole with id {AuthRoleId} got deleted", role.Id);
        return AuthRoleMapper.ToDto(role);
    }

    /// <inheritdoc />
    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification
            = "Only 1 line over the limit of 60; the standard service boilerplate (authorize, normalize, validate, load, concurrency-token check, act in UoW, log, map) that the convention keeps in one method.")]
    public async Task<Result<AuthRoleTranslationDto, Problem>> UpdateAuthRoleTranslationAsync(
        AuthRoleId authRoleId,
        AuthRoleTranslationId authRoleTranslationId,
        AuthRoleTranslationUpdateDto authRoleTranslationUpdateDto,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoles.Update,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // normalize
        authRoleTranslationUpdateDto.CultureCode
            = _lookupNormalizer.NormalizeCultureCode(authRoleTranslationUpdateDto.CultureCode).Value;

        // validation
        ValidationResult validationResult = await _authRoleTranslationUpdateDtoValidator.ValidateServerAsync(
            authRoleTranslationUpdateDto,
            cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationProblem();
        }

        // load translation
        Result<AuthRoleTranslation, Problem> translationResult = await _authRoleManager.GetAuthRoleTranslationByIdAsync(
            authRoleId,
            authRoleTranslationId,
            cancellationToken);
        if (translationResult.IsFaulted)
        {
            return translationResult.Problem;
        }

        AuthRoleTranslation translation = translationResult.Value;

        // validation Concurrency Token
        if (translation.ConcurrencyToken != authRoleTranslationUpdateDto.ConcurrencyToken)
        {
            return ConcurrencyProblem.Instance;
        }

        // act
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            AuthRoleTranslationMapper.ApplyOnEntity(authRoleTranslationUpdateDto, translation);
            Result<AuthRoleTranslation, Problem> updatedResult
                = await _authRoleManager.UpdateAuthRoleTranslationAsync(translation, cancellationToken);
            if (updatedResult.IsFaulted)
            {
                return updatedResult.Problem;
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogDebug(
            "AuthRoleTranslation with authRoleId {AuthRoleId}, authRoleTranslationId {AuthRoleTranslationId} and language {CultureCode} got updated",
            translation.AuthRoleId,
            translation.Id.Value,
            translation.CultureCode.Value);
        return AuthRoleTranslationMapper.ToDto(translation);
    }

    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification
            = "15 lines over the limit of 60; the standard service flow (authorize, normalize the culture code, validate, act in UoW with the duplicate-culture check inside the transaction, log, map) for creating one role translation.")]
    public async Task<Result<AuthRoleTranslationDto, Problem>> CreateAuthRoleTranslationAsync(
        AuthRoleId authRoleId,
        AuthRoleTranslationCreateDto authRoleTranslationCreateDto,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoles.Translation,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // normalize
        authRoleTranslationCreateDto.CultureCode
            = _lookupNormalizer.NormalizeCultureCode(authRoleTranslationCreateDto.CultureCode).Value;

        // validation
        ValidationResult validationResult
            = await _authRoleTranslationCreateDtoValidator.ValidateServerAsync(
                authRoleTranslationCreateDto,
                cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationProblem();
        }

        // act
        AuthRoleTranslation translation = AuthRoleTranslationMapper.ToEntity(authRoleTranslationCreateDto);
        translation.AuthRoleId = authRoleId.Value;
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            // the duplicate culture lookup runs inside the transaction so the write below never uses a stale value
            Result<AuthRole, Problem> roleResult = await _authRoleManager.GetAuthRoleByIdAsync(
                authRoleId,
                false,
                cancellationToken);
            if (roleResult.IsFaulted)
            {
                return roleResult.Problem;
            }

            AuthRoleTranslation? existing
                = roleResult.Value.Translations.FirstOrDefault(x =>
                    x.CultureCode == authRoleTranslationCreateDto.CultureCode);
            if (existing != null)
            {
                return new ValidationProblem
                {
                    Errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                    {
                        // TODO: Translation
                        {
                            nameof(authRoleTranslationCreateDto.CultureCode),
                            ["The translation with the same CultureCode already exists on this role."]
                        },
                    },
                };
            }

            Result<AuthRoleTranslation, Problem> addedResult = await _authRoleManager.AddAuthRoleTranslationAsync(
                translation,
                cancellationToken);
            if (addedResult.IsFaulted)
            {
                return addedResult.Problem;
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogDebug(
            "AuthRoleTranslation with authRoleId {AuthRoleId}, authRoleTranslationId {AuthRoleTranslationId} and language {CultureCode} got created",
            translation.AuthRoleId,
            translation.Id.Value,
            translation.CultureCode.Value);

        return AuthRoleTranslationMapper.ToDto(translation);
    }

    public async Task<Result<AuthRoleTranslationDto, Problem>> DeleteAuthRoleTranslationAsync(
        AuthRoleId authRoleId,
        AuthRoleTranslationId authRoleTranslationId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoles.Translation,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // load translation
        Result<AuthRoleTranslation, Problem> translationResult = await _authRoleManager.GetAuthRoleTranslationByIdAsync(
            authRoleId,
            authRoleTranslationId,
            cancellationToken);
        if (translationResult.IsFaulted)
        {
            return translationResult.Problem;
        }

        AuthRoleTranslation translation = translationResult.Value;

        // act
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            Result<AuthRoleTranslation, Problem> removedResult = await _authRoleManager.RemoveAuthRoleTranslationAsync(
                translation,
                cancellationToken);
            if (removedResult.IsFaulted)
            {
                return removedResult.Problem;
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogDebug(
            "AuthRoleTranslation with roleId {AuthRoleId} authRoleTranslationId {AuthRoleTranslationId} and language {CultureCode} got deleted",
            translation.AuthRoleId,
            translation.Id.Value,
            translation.CultureCode.Value);

        return AuthRoleTranslationMapper.ToDto(translation);
    }

    /// <inheritdoc />
    public async Task<Result<AuthRoleDto, Problem>> GetAuthRoleByIdAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoles.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        Result<AuthRole, Problem> roleResult = await _authRoleManager.GetAuthRoleByIdAsync(
            authRoleId,
            false,
            cancellationToken);

        return roleResult.IsFaulted ? roleResult.Problem : AuthRoleMapper.ToDto(roleResult.Value);
    }

    /// <inheritdoc />
    public Task<Result<PagedResult<AuthRoleDto>, Problem>> GetAuthRolesAsync(
        AuthRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        return GetAuthRolesPrivateAsync(new(request), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<AuthRoleDto>, Problem>> GetAuthRolesPrivateAsync(
        AuthRolePrivateRequest request,
        CancellationToken cancellationToken = default)
    {
        // authorization
        // the <see cref="AuthRolePrivateRequest.IsPublic" /> must be handled
        Problem? rightProblemPrivate = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoles.Read,
            cancellationToken);
        if (rightProblemPrivate != null)
        {
            // does not have private right
            if (!request.IsPublic.HasValue || !request.IsPublic.Value)
            {
                // requested explicit only/including private roles but misses the right. To not return public roles as private ones, we return the error
                return rightProblemPrivate;
            }

            Problem? rightProblemPublic = await _authenticationState.ValidateRightAsync(
                AuthRightsPublic.AuthRoles.Read,
                cancellationToken);
            if (rightProblemPublic != null)
            {
                // does not have public right either
                return rightProblemPublic;
            }

            // has public right, force privateRequest to only public roles
            request.IsPublic = true;
        }

        // act
        Result<PagedResult<AuthRole>, Problem> rolesResult = await _authRoleManager.GetAuthRolesPagedAsync(
            request,
            cancellationToken);
        return rolesResult.IsFaulted ? rolesResult.Problem : rolesResult.Value.Map(AuthRoleMapper.ToDto);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AuthRoleTranslationDto>, Problem>> GetAuthRoleTranslationsAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoles.Translation,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        Result<AuthRole, Problem> roleResult = await _authRoleManager.GetAuthRoleByIdAsync(
            authRoleId,
            false,
            cancellationToken);

        return roleResult.IsFaulted
            ? roleResult.Problem
            : roleResult.Value.Translations.Select(AuthRoleTranslationMapper.ToDto).ToList();
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<AuthRoleWithTranslationsDto>, Problem>> GetAuthRolesWithTranslationsAsync(
        AuthRolePrivateRequest privateRequest,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoles.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        Result<PagedResult<AuthRole>, Problem> rolesResult = await _authRoleManager.GetAuthRolesPagedAsync(
            privateRequest,
            cancellationToken);
        return rolesResult.IsFaulted
            ? rolesResult.Problem
            : rolesResult.Value.Map(AuthRoleMapper.ToWithTranslationsDto);
    }

    /// <inheritdoc />
    public async Task<Result<bool, Problem>> ExistsAuthRoleWithNameAsync(
        string roleName,
        AuthRoleId? excludedRoleId = null,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoles.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        return await _authRoleManager.ExistsAuthRoleWithNameAsync(roleName, excludedRoleId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<AuthRoleDto, Problem>> AddAuthRoleClaimAsync(
        AuthRoleId authRoleId,
        ClaimDto claim,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoleClaims.Create,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // validation
        ValidationResult claimValidationResult = await _claimDtoValidator.ValidateAsync(claim, cancellationToken);
        if (!claimValidationResult.IsValid)
        {
            return claimValidationResult.ToValidationProblem();
        }

        // load role
        Result<AuthRole, Problem> roleResult = await _authRoleManager.GetAuthRoleByIdAsync(
            authRoleId,
            false,
            cancellationToken);
        if (roleResult.IsFaulted)
        {
            return roleResult.Problem;
        }

        AuthRole role = roleResult.Value;

        // act
        Claim newClaim = new(claim.Type, claim.Value);

        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            // update through manager to ensure identities rules are applied
            IdentityResult result = await _authRoleManager.AddClaimAsync(role, newClaim);
            if (!result.Succeeded)
            {
                // TODO: Localize the error message
                return new Problem
                {
                    Title = "Could not add the claim",
                    Detail = string.Join("\n", result.Errors.Select(e => e.Description)),
                };
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogDebug("AuthRole with id {AuthRoleId} got claim {ClaimType} added", role.Id, claim.Type);
        return AuthRoleMapper.ToDto(role);
    }

    /// <inheritdoc />
    public async Task<Result<AuthRoleDto, Problem>> RemoveAuthRoleClaimAsync(
        AuthRoleId authRoleId,
        ClaimDto claim,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoleClaims.Delete,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // validation
        ValidationResult claimValidationResult = await _claimDtoValidator.ValidateAsync(claim, cancellationToken);
        if (!claimValidationResult.IsValid)
        {
            return claimValidationResult.ToValidationProblem();
        }

        // load role
        Result<AuthRole, Problem> roleResult = await _authRoleManager.GetAuthRoleByIdAsync(
            authRoleId,
            false,
            cancellationToken);
        if (roleResult.IsFaulted)
        {
            return roleResult.Problem;
        }

        AuthRole role = roleResult.Value;

        // act
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            // a role can hold multiple values per type, so the pair of type and value identifies the claim
            Claim? existingClaim = (await _authRoleManager.GetClaimsAsync(role)).FirstOrDefault(current =>
                string.Equals(current.Type, claim.Type, StringComparison.Ordinal) &&
                string.Equals(current.Value, claim.Value, StringComparison.Ordinal));
            if (existingClaim == null)
            {
                return NotFoundProblem.Instance;
            }

            IdentityResult result = await _authRoleManager.RemoveClaimAsync(role, existingClaim);
            if (!result.Succeeded)
            {
                // TODO: Localize the error message
                return new Problem
                {
                    Title = "Could not remove the claim",
                    Detail = string.Join("\n", result.Errors.Select(e => e.Description)),
                };
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogDebug("AuthRole with id {AuthRoleId} got claim {ClaimType} removed", role.Id, claim.Type);
        return AuthRoleMapper.ToDto(role);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<ClaimDto>, Problem>> GetAuthRoleClaimsAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoleClaims.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // load role
        Result<AuthRole, Problem> roleResult = await _authRoleManager.GetAuthRoleByIdAsync(
            authRoleId,
            true,
            cancellationToken);
        if (roleResult.IsFaulted)
        {
            return roleResult.Problem;
        }

        // act
        return (await _authRoleManager.GetClaimsAsync(roleResult.Value))
            .Select(current => new ClaimDto { Type = current.Type, Value = current.Value })
            .ToList();
    }
}
