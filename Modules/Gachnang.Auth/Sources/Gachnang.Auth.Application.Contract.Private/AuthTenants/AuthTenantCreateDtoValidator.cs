using FluentValidation;
using FluentValidation.Results;
using Gachnang.Core;
using Gachnang.Core.Extensions;
using Gachnang.Core.Problems;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Types;
namespace Gachnang.Auth.AuthTenants;

/// <summary>Validator for <see cref="AuthTenantCreateDto" />.</summary>
public sealed class AuthTenantCreateDtoValidator : AbstractValidator<AuthTenantCreateDto>
{
    /// <summary>Initializes a new instance of the <see cref="AuthTenantCreateDtoValidator" /> class.</summary>
    public AuthTenantCreateDtoValidator()
    {
        RulesForAuthTenantCreateDto(this);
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

                        Result<bool, Problem> exists = await tenantService.ExistsTenantWithNameAsync(
                            tenantName,
                            cancellationToken: cancellationToken);
                        return exists.IsSuccess && !exists.Value;
                    })
                    // TODO: Add localization support
                    .WithMessage("The tenant name must be unique.");
            });
    }

    internal static void RulesForAuthTenantCreateDto<T>(AbstractValidator<T> validator)
        where T : AuthTenantCreateDto
    {
        validator
            .RuleFor(x => x.TenantName)
            .NotEmpty()
            .MinimumLength(TenantConsts.MinTenantNameLength)
            .MaximumLength(TenantConsts.MaxTenantNameLength);
    }

    /// <summary>
    ///     Validates the specified instance using the <see cref="ValidationRuleSets.Server" /> rule set with additional
    ///     context data.
    /// </summary>
    public Task<ValidationResult> ValidateServerAsync(
        AuthTenantCreateDto instance,
        IAuthTenantServicePrivate authTenantServicePrivate,
        CancellationToken cancellation = default)
    {
        return this.ValidateAsync(
            instance,
            ValidationRuleSets.ValidationStrategyIncludingRuleSetServer,
            [new(nameof(IAuthTenantServicePrivate), authTenantServicePrivate)],
            cancellation);
    }
}