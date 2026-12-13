using System.Text.Json.Serialization;

namespace Gachnang.Core.Problems;

/// <summary>Defines a problem because the requested resource is not found.</summary>
public sealed class NotFoundProblem : Problem
{
    /// <summary>Represents the default HTTP status code for this problem.</summary>
    private const int DefaultHttpStatusCode = 404;

    /// <summary>Represents the instance of this problem.
    ///     <para>For better performance, always use this instance instead of creating a new one.</para>
    /// </summary>
    public static NotFoundProblem Instance { get; } = new();

    /// <inheritdoc />
    public override int Status => DefaultHttpStatusCode;

    /// <inheritdoc />
    [JsonIgnore]
    public override string InstanceType => nameof(NotFoundProblem);
}
