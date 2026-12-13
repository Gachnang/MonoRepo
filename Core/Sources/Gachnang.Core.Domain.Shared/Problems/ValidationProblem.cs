using System.Text.Json.Serialization;

namespace Gachnang.Core.Problems;

/// <summary>Defines a problem because of validation problem.</summary>
public sealed class ValidationProblem : Problem
{
    /// <summary>Represents the default HTTP status code for this problem.</summary>
    private const int DefaultHttpStatusCode = 400;

    /// <inheritdoc />
    public override int Status => DefaultHttpStatusCode;

    /// <inheritdoc />
    [JsonIgnore]
    public override string InstanceType => nameof(ValidationProblem);

    /// <summary>
    ///     Gets the validation errors.
    ///     <para>
    ///         The key is the name of the property that has the validation error and the value is an array of strings that
    ///         describe the validation error.
    ///     </para>
    /// </summary>
    public IDictionary<string, string[]> Errors { get; set; }
        = new Dictionary<string, string[]>(StringComparer.Ordinal);
}
