namespace Gachnang.Core.Problems;

/// <summary>Represents a <see cref="Problem" /> as Exception.</summary>
public sealed class ProblemException : Exception
{
    /// <summary>Initializes a new instance of the ProblemException class with a default problem detail.</summary>
    public ProblemException()
    {
        Problem = new();
    }

    /// <summary>Initializes a new instance of the ProblemException class with a default problem detail.</summary>
    public ProblemException(string message) : base(message)
    {
        Problem = new() { Title = Message };
    }

    /// <summary>Initializes a new instance of the ProblemException class with a default problem detail.</summary>
    public ProblemException(string message, Exception innerException) : base(message, innerException)
    {
        Problem = new() { Title = Message };
    }

    /// <summary>Initializes a new instance of the <see cref="ProblemException" /> class.</summary>
    public ProblemException(Problem problem)
    {
        Problem = problem;
    }

    /// <summary>Initializes a new instance of the <see cref="ProblemException" /> class.</summary>
    public ProblemException(Problem problem, Exception innerException) : base(null, innerException)
    {
        Problem = problem;
    }

    /// <summary>The problem represented by this exception.</summary>
    public Problem Problem { get; }

    /// <inheritdoc />
    public override string Message => Problem.ToString();
}
