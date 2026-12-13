using FluentValidation;
using FluentValidation.Results;
using Gachnang.Core;
using Gachnang.Core.Extensions;
using Gachnang.Core.Problems;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Types;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Validator for <see cref="AuthUserCreateDto" />.</summary>
public sealed class AuthUserCreateDtoValidator : AbstractValidator<AuthUserCreateDto>
{
    /// <summary>Initializes a new instance of the <see cref="AuthUserCreateDtoValidator" /> class.</summary>
    public AuthUserCreateDtoValidator()
    {
        RuleFor(x => x.UserName)
            .NotEmpty()
            .MinimumLength(AuthUserConsts.MinUserNameLength)
            .MaximumLength(AuthUserConsts.MaxUserNameLength);

        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(AuthUserConsts.MaxEmailLength);

        // Server-side validation rules. Uniqueness is checked by the service, so a failing lookup stays a real problem
        // instead of pretending the value is taken; keep in mind that uniqueness is per tenant.
        RuleSet(
            ValidationRuleSets.Server,
            () =>
            {
                RuleFor(x => x.UserName)
                    .MustAsync(async (_, userName, context, cancellationToken) =>
                    {
                        (IAuthUserServicePrivate authUserService, UserId? excludedUserId)
                            = AuthUserValidationContext.Extract(context);

                        Result<bool, Problem> exists = await authUserService.ExistsAuthUserWithNameAsync(
                            userName!,
                            excludedUserId,
                            cancellationToken);
                        return exists.IsSuccess && !exists.Value;
                    })
                    // TODO: Add localization support
                    .WithMessage("The user name must be unique.");

                RuleFor(x => x.Email)
                    .MustAsync(async (_, email, context, cancellationToken) =>
                    {
                        (IAuthUserServicePrivate authUserService, UserId? excludedUserId)
                            = AuthUserValidationContext.Extract(context);

                        Result<bool, Problem> exists = await authUserService.ExistsAuthUserWithEmailAsync(
                            email!,
                            excludedUserId,
                            cancellationToken);
                        return exists.IsSuccess && !exists.Value;
                    })
                    // TODO: Add localization support
                    .WithMessage("The email must be unique.");
            });
    }

    /// <summary>
    ///     Validates the specified instance using the <see cref="ValidationRuleSets.Server" /> rule set with additional
    ///     context data.
    /// </summary>
    public Task<ValidationResult> ValidateServerAsync(
        AuthUserCreateDto instance,
        IAuthUserServicePrivate authUserServicePrivate,
        CancellationToken cancellation = default)
    {
        return this.ValidateAsync(
            instance,
            ValidationRuleSets.ValidationStrategyIncludingRuleSetServer,
            [new(nameof(IAuthUserServicePrivate), authUserServicePrivate)],
            cancellation);
    }
}
