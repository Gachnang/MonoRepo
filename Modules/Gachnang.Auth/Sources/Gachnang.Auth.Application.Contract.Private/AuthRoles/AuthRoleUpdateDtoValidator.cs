using FluentValidation;
using FluentValidation.Results;
using Gachnang.Auth.AuthRights;
using Gachnang.Core;
using Gachnang.Core.Extensions;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Defines the validator for <see cref="AuthRoleUpdateDto" />.</summary>
public sealed class AuthRoleUpdateDtoValidator : AbstractValidator<AuthRoleUpdateDto>
{
    /// <inheritdoc />
    public AuthRoleUpdateDtoValidator()
    {
        AuthRoleCreateDtoValidator.RulesForAuthRoleCreateDto(this);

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

                        if (!context.RootContextData.TryGetValue(nameof(AuthRoleId), out object? idObject) ||
                            idObject is not AuthRoleId authRoleId)
                        {
                            throw new InvalidOperationException(
                                $"{nameof(AuthRightId)} not found in validationContext.");
                        }

                        Result<bool, Problem> exists
                            = await authRoleService.ExistsAuthRoleWithNameAsync(name, authRoleId, cancellationToken);

                        return exists.IsSuccess && !exists.Value;
                    })
                    // TODO: Add localization support
                    .WithMessage("The role name must be unique.");
            });
    }

    /// <summary>
    ///     Validates the specified instance using the <see cref="ValidationRuleSets.Server" /> rule set with additional
    ///     context data.
    /// </summary>
    public Task<ValidationResult> ValidateServerAsync(
        AuthRoleUpdateDto instance,
        AuthRoleId authRoleId,
        IAuthRoleServicePrivate authRoleServicePrivate,
        CancellationToken cancellation = default)
    {
        return this.ValidateAsync(
            instance,
            ValidationRuleSets.ValidationStrategyIncludingRuleSetServer,
            [
                new(nameof(IAuthRoleServicePrivate), authRoleServicePrivate),
                new(nameof(AuthRoleId), authRoleId),
            ],
            cancellation);
    }
}
