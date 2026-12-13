using FluentValidation;
using FluentValidation.Internal;
using FluentValidation.Results;

namespace Gachnang.Core.Extensions;

/// <summary>Defines extension methods for <see cref="IValidator{T}" />.</summary>
public static class ValidatorExtensions
{
    /// <summary>Validates the specified instance using the <see cref="ValidationRuleSets.Server" /> rule set.</summary>
    /// <param name="validator">The validator</param>
    /// <param name="instance">The instance to validate</param>
    /// <param name="options">Callback to configure additional options</param>
    /// <param name="contextData">The context data to be used in the validation context.
    ///     <para>Gets added to the validation contexts <see cref="ValidationContext{T}.RootContextData" /> dictionary.</para>
    /// </param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    public static Task<ValidationResult> ValidateAsync<TInstance>(
        this IValidator<TInstance> validator,
        TInstance instance,
        Action<ValidationStrategy<TInstance>> options,
        ReadOnlySpan<KeyValuePair<string, object?>> contextData,
        CancellationToken cancellationToken = default)
    {
        ValidationContext<TInstance> validationContext
            = ValidationContext<TInstance>.CreateWithOptions(instance, options);

        foreach ((string key, object? value) in contextData)
        {
            validationContext.RootContextData[key] = value;
        }

        return validator.ValidateAsync(validationContext, cancellationToken);
    }
}
