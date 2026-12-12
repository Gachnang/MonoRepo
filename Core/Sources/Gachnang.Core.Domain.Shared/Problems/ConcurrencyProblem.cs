using System.Text.Json.Serialization;

namespace Gachnang.Core.Problems;

/// <summary>Defines a problem because of a concurrency problem.</summary>
public sealed class ConcurrencyProblem : Problem
{
    /// <summary>Represents the default HTTP status code for this problem.</summary>
    private const int DefaultHttpStatusCode = 409;

    /// <summary>Represents the instance of this problem.
    ///     <para>For better performance, always use this instance instead of creating a new one.</para>
    /// </summary>
    public static ConcurrencyProblem Instance { get; } = new();

    /// <inheritdoc />
    public override int Status => DefaultHttpStatusCode;

    /// <inheritdoc />
    [JsonIgnore]
    public override string InstanceType => nameof(ConcurrencyProblem);
}
