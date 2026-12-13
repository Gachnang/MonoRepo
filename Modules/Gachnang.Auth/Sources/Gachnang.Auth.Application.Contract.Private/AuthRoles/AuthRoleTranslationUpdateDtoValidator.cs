using FluentValidation;
using FluentValidation.Results;
using Gachnang.Core;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Defines the validator for <see cref="AuthRoleTranslationUpdateDto" />.</summary>
public sealed class AuthRoleTranslationUpdateDtoValidator : AbstractValidator<AuthRoleTranslationUpdateDto>
{
    /// <summary>Initializes a new instance of the <see cref="AuthRoleTranslationUpdateDtoValidator" /> class.</summary>
    public AuthRoleTranslationUpdateDtoValidator()
    {
        AuthRoleTranslationCreateDtoValidator.RulesForAuthRoleTranslationCreateDto(this);
    }

    /// <summary>
    ///     Validates the specified instance using the <see cref="ValidationRuleSets.Server" /> rule set with additional
    ///     context data.
    /// </summary>
    public Task<ValidationResult> ValidateServerAsync(
        AuthRoleTranslationUpdateDto instance,
        CancellationToken cancellation = default)
    {
        return this.ValidateAsync(instance, ValidationRuleSets.ValidationStrategyIncludingRuleSetServer, cancellation);
    }
}
