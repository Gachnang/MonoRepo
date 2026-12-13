using FluentValidation;
using FluentValidation.Results;
using Gachnang.Core;
using Gachnang.Core.Extensions;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;

namespace Gachnang.Auth.AuthRights;

/// <summary>Defines the validator for <see cref="AuthRightCreateDto" />.</summary>
public sealed class AuthRightCreateDtoValidator : AbstractValidator<AuthRightCreateDto>
{
    /// <summary>Initializes a new instance of the <see cref="AuthRightCreateDtoValidator" /> class.</summary>
    public AuthRightCreateDtoValidator()
    {
        RulesForAuthRightCreateDto(this);

        // Server-side validation rules
        RuleSet(
            ValidationRuleSets.Server,
            () =>
            {
                RuleFor(x => x.RightName)
                    .MustAsync(async (_, rightName, context, cancellationToken) =>
                    {
                        if (!context.RootContextData.TryGetValue(
                                nameof(IAuthRightServicePrivate),
                                out object? authRightServiceObj) ||
                            authRightServiceObj is not IAuthRightServicePrivate authRightService)
                        {
                            throw new InvalidOperationException(
                                $"{nameof(IAuthRightServicePrivate)} not found in validationContext.");
                        }

                        Result<bool, Problem> exists = await authRightService.ExistsAuthRightWithNameAsync(
                            rightName,
                            cancellationToken: cancellationToken);

                        return exists.IsSuccess && !exists.Value;
                    })
                    // TODO: Add localization support
                    .WithMessage("The right name must be unique.");
            });
    }

    /// <summary>Defines the rules for <see cref="AuthRightCreateDto" />.</summary>
    internal static void RulesForAuthRightCreateDto<T>(AbstractValidator<T> validator)
        where T : AuthRightCreateDto
    {
        validator
            .RuleFor(x => x.RightName)
            .NotEmpty()
            .MinimumLength(AuthRightConsts.MinRightNameLength)
            .MaximumLength(AuthRightConsts.MaxRightNameLength);
    }

    /// <summary>
    ///     Validates the specified instance using the <see cref="ValidationRuleSets.Server" /> rule set with additional
    ///     context data.
    /// </summary>
    public Task<ValidationResult> ValidateServerAsync(
        AuthRightCreateDto instance,
        IAuthRightServicePrivate authRightServicePrivate,
        CancellationToken cancellation = default)
    {
        return this.ValidateAsync(
            instance,
            ValidationRuleSets.ValidationStrategyIncludingRuleSetServer,
            [new(nameof(IAuthRightServicePrivate), authRightServicePrivate)],
            cancellation);
    }
}
