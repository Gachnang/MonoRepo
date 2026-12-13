using System.Diagnostics.CodeAnalysis;

namespace Gachnang.Core.Common;

/// <summary>Defines a generator for GUIDs.</summary>
[ExcludeFromCodeCoverage(Justification = "Just an abstraction of Guid.Create, no test needed")]
internal sealed class GuidGenerator : IGuidGenerator
{
    private readonly TimeProvider _timeProvider;

    /// <summary>Initializes a new instance of the <see cref="GuidGenerator" /> class.</summary>
    public GuidGenerator(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public Guid Create()
    {
        return Guid.CreateVersion7(_timeProvider.GetLocalNow());
    }
}
