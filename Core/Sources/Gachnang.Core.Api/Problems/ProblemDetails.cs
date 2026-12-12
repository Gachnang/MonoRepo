using System.Text.Json.Serialization;

namespace Gachnang.Core.Problems;

/// <summary>
///     Wraps the <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails" /> class into <see cref="Problem" />. That is
///     needed so <see cref="InstanceType" /> is first parameter to allow polymorphic deserialization of
///     <see cref="Problem" />.
/// </summary>
internal sealed class ProblemDetails : Microsoft.AspNetCore.Mvc.ProblemDetails, IProblem
{
    /// <inheritdoc />
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    [JsonPropertyOrder(-6)]
    [JsonPropertyName("instanceType")]
    public string InstanceType { get; set; } = nameof(Problem);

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
