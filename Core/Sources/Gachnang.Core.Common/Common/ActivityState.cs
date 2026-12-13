using System.Diagnostics;

namespace Gachnang.Core.Common;

/// <summary>Defines the state of the current activity.</summary>
internal sealed class ActivityState : IActivityState
{
    /// <inheritdoc />
    public string? TraceId => Activity.Current?.TraceId.ToString();

    /// <inheritdoc />
    public string? SpanId => Activity.Current?.SpanId.ToString();

    /// <inheritdoc />
    public string? ParentId => Activity.Current?.ParentId;
}
