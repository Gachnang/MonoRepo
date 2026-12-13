using FluentValidation.Results;
using Gachnang.Core.Problems;

namespace Gachnang.Core.Extensions;

/// <summary>Extensions for <see cref="ValidationResult" />.</summary>
public static class ValidationResultExtensions
{
    /// <summary>Converts a validation result into a validation problem object.</summary>
    /// <param name="validationResult">The <see cref="ValidationResult" /> to get a <see cref="ValidationProblem" /> from.</param>
    /// <param name="title">Specifies a custom title for the validation problem, defaulting to 'Validation failed'.
    ///     <para>Should somehow be translated...</para>
    /// </param>
    public static ValidationProblem ToValidationProblem(
        this ValidationResult validationResult,
        string title = "Validation failed")
    {
        return new() { Title = title, Detail = validationResult.ToString(), Errors = validationResult.ToDictionary()! };
    }
}
