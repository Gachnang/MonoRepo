using System.Diagnostics;

namespace Gachnang.Core.Common;

/// <summary>
///     Represents the state of the current activity.
///     <para>
///         <see cref="Activity" /> represents operation with context to be used for logging. See
///         <see href="https://learn.microsoft.com/en-us/dotnet/core/diagnostics/distributed-tracing-concepts#activity-ids" />
///         for more details
///     </para>
///     <para>
///         In the W3C TraceContext standard, every trace is assigned a globally unique 16-byte trace-id (
///         <see cref="TraceId" />), and every Activity within the trace is assigned a unique 8-byte span-id (
///         <see cref="SpanId" />). Each Activity records the trace-id, its own span-id, and the span-id of its parent (
///         <see cref="ParentId" />).
///     </para>
/// </summary>
public interface IActivityState
{
    /// <summary>Gets the trace identifier of the current activity as a 32 character hexadecimal string.</summary>
    string? TraceId { get; }

    /// <summary>Gets the span identifier of the current activity as a 16 character hexadecimal string.</summary>
    string? SpanId { get; }

    /// <summary>
    ///     Gets the parent identifier of the current activity.
    ///     <para>
    ///         In format "00-{trace-id}-{span-id}-{trace-flags}" = 2 (version) + 1 (hyphen) + 32 (trace-id) + 1 (hyphen) +
    ///         16 (span-id) + 1 (hyphen) + 2 (trace-flags) = 55 character string.
    ///     </para>
    /// </summary>
    string? ParentId { get; }
}
