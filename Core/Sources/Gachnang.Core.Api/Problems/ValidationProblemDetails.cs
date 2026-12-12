using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Gachnang.Core.Problems;

/// <summary>
///     Wraps the <see cref="Microsoft.AspNetCore.Mvc.ValidationProblemDetails" /> class into
///     <see cref="ValidationProblem" />. That is needed so <see cref="InstanceType" /> is first parameter to allow
///     polymorphic deserialization of <see cref="Problem" />.
/// </summary>
internal sealed class ValidationProblemDetails : Microsoft.AspNetCore.Mvc.ValidationProblemDetails, IProblem
{
    /// <summary>Initializes a new instance of <see cref="ValidationProblemDetails" />.</summary>
    public ValidationProblemDetails() { }

    /// <summary>
    ///     Initializes a new instance of <see cref="ValidationProblemDetails" /> using the specified
    ///     <paramref name="modelState" />.
    /// </summary>
    /// <param name="modelState"><see cref="ModelStateDictionary" /> containing the validation errors.</param>
    public ValidationProblemDetails(ModelStateDictionary modelState) : base(modelState) { }

    /// <summary>
    ///     Initializes a new instance of <see cref="ValidationProblemDetails" /> using the specified
    ///     <paramref name="errors" />.
    /// </summary>
    /// <param name="errors">The validation errors.</param>
    public ValidationProblemDetails(IDictionary<string, string[]> errors) : base(errors) { }

    /// <inheritdoc />
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    [JsonPropertyOrder(-6)]
    [JsonPropertyName("instanceType")]
    public string InstanceType { get; set; } = nameof(ValidationProblem);

    /// <inheritdoc />
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    [JsonPropertyOrder(-3)]
    [JsonPropertyName("status")]
    public new int Status
    {
        get => base.Status ?? 500;
        set => base.Status = value;
    }
}
