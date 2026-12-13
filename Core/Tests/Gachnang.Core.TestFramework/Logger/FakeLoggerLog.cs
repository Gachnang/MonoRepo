using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

// ReSharper disable MemberCanBeProtected.Global Reason: Core-Library

namespace Gachnang.Core.Logger;

/// <summary>Represents a log entry created by the fake logger.</summary>
[DebuggerDisplay("[{LogLevel}]{CategoryName}: {Message}")]
[SuppressMessage(
    "ReSharper",
    "UnusedAutoPropertyAccessor.Global",
    Justification
        = "FakeLoggerLog captures the arguments of the ILogger.Log call for test assertions; EventId is part of that captured entry shape.")]
public class FakeLoggerLog
{
    /// <summary>Initializes a new instance of the <see cref="FakeLoggerLog" /> class.</summary>
    /// <param name="categoryName">The category name for the log.</param>
    /// <param name="logLevel">The log level.</param>
    /// <param name="eventId">The event ID.</param>
    /// <param name="state">The state object.</param>
    /// <param name="exception">The exception associated with the log, if any.</param>
    /// <param name="formatter">The function to create a message string.</param>
    public FakeLoggerLog(
        string? categoryName,
        LogLevel logLevel,
        EventId eventId,
        object state,
        Exception? exception,
        Func<object, Exception?, string> formatter)
    {
        CategoryName = categoryName;
        LogLevel = logLevel;
        EventId = eventId;
        State = state;
        Exception = exception;
        Formatter = formatter;
    }

    /// <summary>Gets the category name for the log.</summary>
    public string? CategoryName { get; }

    /// <summary>Gets the log level.</summary>
    public LogLevel LogLevel { get; }

    /// <summary>Gets the event ID.</summary>
    public EventId EventId { get; }

    /// <summary>Gets the state object.</summary>
    public object State { get; }

    /// <summary>Gets the exception associated with the log, if any.</summary>
    public Exception? Exception { get; }

    /// <summary>Gets the function to create a message string.</summary>
    public Func<object, Exception?, string> Formatter { get; }

    /// <summary>Gets formatted message string based on the current state and exception.</summary>
    public string Message => Formatter(State, Exception);
}

/// <summary>Represents a log entry created by the fake logger with a specific state type.</summary>
/// <typeparam name="TState">The type of the state object.</typeparam>
public sealed class FakeLoggerLog<TState> : FakeLoggerLog
{
    /// <summary>Initializes a new instance of the <see cref="FakeLoggerLog{TState}" /> class.</summary>
    /// <param name="categoryName">The category name for the log.</param>
    /// <param name="logLevel">The log level.</param>
    /// <param name="eventId">The event ID.</param>
    /// <param name="state">The state object.</param>
    /// <param name="exception">The exception associated with the log, if any.</param>
    /// <param name="formatter">The function to create a message string.</param>
    public FakeLoggerLog(
        string? categoryName,
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter) : base(
        categoryName,
        logLevel,
        eventId,
        state!,
        exception,
        (s, e) => formatter((TState)s, e)) { }
}
