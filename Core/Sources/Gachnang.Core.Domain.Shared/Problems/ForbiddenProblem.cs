using System.Text.Json.Serialization;

namespace Gachnang.Core.Problems;

/// <summary>Defines a problem because of forbidden access.</summary>
public sealed class ForbiddenProblem : Problem
{
    /// <summary>Represents the default HTTP status code for this problem.</summary>
    private const int DefaultHttpStatusCode = 403;

    /// <summary>Initializes a new instance of the <see cref="ForbiddenProblem" /> class with the specified missing right.</summary>
    /// <param name="missingRight">The name of the right or permission that is missing, which caused the forbidden problem.</param>
    public ForbiddenProblem(string missingRight)
    {
        MissingRight = missingRight;
    }

    /// <summary>The name of the right or permission that is missing, which caused the forbidden problem.</summary>
    public string MissingRight { get; }

    /// <inheritdoc />
    public override int Status => DefaultHttpStatusCode;

    /// <inheritdoc />
    [JsonIgnore]
    public override string InstanceType => nameof(ForbiddenProblem);
}
