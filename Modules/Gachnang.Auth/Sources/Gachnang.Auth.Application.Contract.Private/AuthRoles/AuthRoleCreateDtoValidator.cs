using FluentValidation;
using FluentValidation.Results;
using Gachnang.Core;
using Gachnang.Core.Extensions;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Defines the validator for <see cref="AuthRoleCreateDto" />.</summary>
public sealed class AuthRoleCreateDtoValidator : AbstractValidator<AuthRoleCreateDto>
{
    /// <summary>Initializes a new instance of the <see cref="AuthRoleCreateDtoValidator" /> class.</summary>
    public AuthRoleCreateDtoValidator()
    {
        RulesForAuthRoleCreateDto(this);

        // Server-side validation rules
        RuleSet(
            ValidationRuleSets.Server,
            () =>
            {
                RuleFor(x => x.Name)
                    .MustAsync(async (_, name, context, cancellationToken) =>
                    {
                        if (!context.RootContextData.TryGetValue(
                                nameof(IAuthRoleServicePrivate),
                                out object? authRoleServiceObj) ||
                            authRoleServiceObj is not IAuthRoleServicePrivate authRoleService)
                        {
                            throw new InvalidOperationException(
                                $"{nameof(IAuthRoleServicePrivate)} not found in validationContext.");
                        }

                        Result<bool, Problem> exists = await authRoleService.ExistsAuthRoleWithNameAsync(
                            name,
                            cancellationToken: cancellationToken);

                        return exists.IsSuccess && !exists.Value;
                    })
                    // TODO: Add localization support
                    .WithMessage("The role name must be unique.");
            });
    }

    /// <summary>Defines the rules for <see cref="AuthRoleCreateDto" />.</summary>
    internal static void RulesForAuthRoleCreateDto<T>(AbstractValidator<T> validator)
        where T : AuthRoleCreateDto
    {
        validator
            .RuleFor(x => x.Name)
            .NotEmpty()
            .MinimumLength(AuthRoleConsts.MinRoleNameLength)
            .MaximumLength(AuthRoleConsts.MaxRoleNameLength);
    }

    /// <summary>
    ///     Validates the specified instance using the <see cref="ValidationRuleSets.Server" /> rule set with additional
    ///     context data.
    /// </summary>
    public Task<ValidationResult> ValidateServerAsync(
        AuthRoleCreateDto instance,
        IAuthRoleServicePrivate authRoleServicePrivate,
        CancellationToken cancellation = default)
    {
        return this.ValidateAsync(
            instance,
            ValidationRuleSets.ValidationStrategyIncludingRuleSetServer,
            [new(nameof(IAuthRoleServicePrivate), authRoleServicePrivate)],
            cancellation);
    }
}
