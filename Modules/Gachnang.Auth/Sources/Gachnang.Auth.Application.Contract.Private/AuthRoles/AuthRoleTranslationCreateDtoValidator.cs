using FluentValidation;
using FluentValidation.Results;
using Gachnang.Core;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Defines the validator for <see cref="AuthRoleTranslationCreateDto" />.</summary>
public sealed class AuthRoleTranslationCreateDtoValidator : AbstractValidator<AuthRoleTranslationCreateDto>
{
    /// <summary>Initializes a new instance of the <see cref="AuthRoleTranslationCreateDtoValidator" /> class.</summary>
    public AuthRoleTranslationCreateDtoValidator()
    {
        RulesForAuthRoleTranslationCreateDto(this);
    }

    /// <summary>Defines the rules for <see cref="AuthRoleTranslationCreateDto" />.</summary>
    internal static void RulesForAuthRoleTranslationCreateDto<T>(AbstractValidator<T> validator)
        where T : AuthRoleTranslationCreateDto
    {
        validator
            .RuleFor(x => x.TranslatedName)
            .NotEmpty()
            .MinimumLength(AuthRoleConsts.MinRoleNameLength)
            .MaximumLength(AuthRoleConsts.MaxRoleNameLength);
    }

    /// <summary>
    ///     Validates the specified instance using the <see cref="ValidationRuleSets.Server" /> rule set with additional
    ///     context data.
    /// </summary>
    public Task<ValidationResult> ValidateServerAsync(
        AuthRoleTranslationCreateDto instance,
        CancellationToken cancellation = default)
    {
        return this.ValidateAsync(instance, ValidationRuleSets.ValidationStrategyIncludingRuleSetServer, cancellation);
    }
}
