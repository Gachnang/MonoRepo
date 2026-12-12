using FluentValidation;
using FluentValidation.Results;
using Gachnang.Core;
using Gachnang.Core.Extensions;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;

namespace Gachnang.Auth.AuthRights;

/// <summary>Validator for <see cref="AuthRightUpdateDto" />.</summary>
/// <example>
///     ValidationContext&lt;AuthRightUpdateDto&gt; validationContext = new(authRightUpdateDto) { RootContextData = {
///     [nameof(IEntity&lt;Guid&gt;.Id)] = authRightId } };
/// </example>
public sealed class AuthRightUpdateDtoValidator : AbstractValidator<AuthRightUpdateDto>
{
    /// <summary>Initializes a new instance of the <see cref="AuthRightUpdateDtoValidator" /> class.</summary>
    public AuthRightUpdateDtoValidator()
    {
        AuthRightCreateDtoValidator.RulesForAuthRightCreateDto(this);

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

                        if (!context.RootContextData.TryGetValue(nameof(AuthRightId), out object? idObject) ||
                            idObject is not AuthRightId authRightId)
                        {
                            throw new InvalidOperationException(
                                $"{nameof(AuthRightId)} not found in validationContext.");
                        }

                        Result<bool, Problem> exists = await authRightService.ExistsAuthRightWithNameAsync(
                            rightName,
                            authRightId,
                            cancellationToken);

                        return exists.IsSuccess && !exists.Value;
                    })
                    // TODO: Add localization support
                    .WithMessage("The right name must be unique.");
            });
    }

    /// <summary>
    ///     Validates the specified instance using the <see cref="ValidationRuleSets.Server" /> rule set with additional
    ///     context data.
    /// </summary>
    public Task<ValidationResult> ValidateServerAsync(
        AuthRightUpdateDto instance,
        AuthRightId authRightId,
        IAuthRightServicePrivate authRightServicePrivate,
        CancellationToken cancellation = default)
    {
        return this.ValidateAsync(
            instance,
            ValidationRuleSets.ValidationStrategyIncludingRuleSetServer,
            [
                new(nameof(IAuthRightServicePrivate), authRightServicePrivate),
                new(nameof(AuthRightId), authRightId),
            ],
            cancellation);
    }
}
