using FluentValidation;
using FluentValidation.Results;
using Gachnang.Core;
using Gachnang.Core.Extensions;
using Gachnang.Core.Problems;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Types;

namespace Gachnang.Auth.AuthTenants;

/// <summary>Validator for <see cref="AuthTenantUpdateDto" />.</summary>
public sealed class AuthTenantUpdateDtoValidator : AbstractValidator<AuthTenantUpdateDto>
{
    /// <summary>Initializes a new instance of the <see cref="AuthTenantUpdateDtoValidator" /> class.</summary>
    public AuthTenantUpdateDtoValidator()
    {
        AuthTenantCreateDtoValidator.RulesForAuthTenantCreateDto(this);
        // Server-side validation rules
        RuleSet(
            ValidationRuleSets.Server,
            () =>
            {
                RuleFor(x => x.TenantName)
                    .MustAsync(async (_, tenantName, context, cancellationToken) =>
                    {
                        if (!context.RootContextData.TryGetValue(
                                nameof(IAuthTenantServicePrivate),
                                out object? tenantServiceObj) ||
                            tenantServiceObj is not IAuthTenantServicePrivate tenantService)
                        {
                            throw new InvalidOperationException(
                                $"{nameof(IAuthTenantServicePrivate)} not found in validationContext.");
                        }

                        if (!context.RootContextData.TryGetValue(nameof(TenantId), out object? idObject) ||
                            idObject is not TenantId tenantId)
                        {
                            throw new InvalidOperationException($"{nameof(TenantId)} not found in validationContext.");
                        }

                        Result<bool, Problem> exists = await tenantService.ExistsTenantWithNameAsync(
                            tenantName,
                            tenantId,
                            cancellationToken);
                        return exists.IsSuccess && !exists.Value;
                    })
                    // TODO: Add localization support
                    .WithMessage("The tenant name must be unique.");
            });
    }

    /// <summary>
    ///     Validates the specified instance using the <see cref="ValidationRuleSets.Server" /> rule set with additional
    ///     context data.
    /// </summary>
    public Task<ValidationResult> ValidateServerAsync(
        AuthTenantUpdateDto instance,
        TenantId tenantId,
        IAuthTenantServicePrivate authTenantServicePrivate,
        CancellationToken cancellation = default)
    {
        return this.ValidateAsync(
            instance,
            ValidationRuleSets.ValidationStrategyIncludingRuleSetServer,
            [
                new(nameof(IAuthTenantServicePrivate), authTenantServicePrivate),
                new(nameof(TenantId), tenantId),
            ],
            cancellation);
    }
}
