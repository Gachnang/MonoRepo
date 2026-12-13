using FluentValidation;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Validator for <see cref="ClaimDto" />.</summary>
public sealed class ClaimDtoValidator : AbstractValidator<ClaimDto>
{
    /// <summary>Initializes a new instance of the <see cref="ClaimDtoValidator" /> class.</summary>
    public ClaimDtoValidator()
    {
        RuleFor(x => x.Type).NotEmpty().MaximumLength(AuthUserConsts.MaxClaimTypeLength);

        RuleFor(x => x.Value).MaximumLength(AuthUserConsts.MaxClaimValueLength);
    }
}
