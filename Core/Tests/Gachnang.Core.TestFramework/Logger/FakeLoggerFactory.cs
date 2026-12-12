using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

// ReSharper disable UnusedMember.Global Reason: Core-Library

namespace Gachnang.Core.Logger;

/// <summary>A factory for creating fake loggers for testing purposes.</summary>
public sealed class FakeLoggerFactory : ILoggerFactory
{
    private readonly bool _logToConsole;
    private readonly ConcurrentQueue<FakeLoggerLog> _logs = new();
    private readonly LogLevel _minLogLevel;
    private readonly Dictionary<string, LogLevel>? _minLogLevelPerCategory;

    /// <summary>Initializes a new instance of the <see cref="FakeLoggerFactory" /> class.</summary>
    /// <param name="minLogLevel">Specifies the minimum log level for the logger to capture messages.</param>
    /// <param name="minLogLevelPerCategory">
    ///     Allows setting different minimum log levels for specific logging categories.
    ///     String must be equal as the full name of the type.
    /// </param>
    /// <param name="logToConsole">Specifies whether the logger should log to the console.</param>
    public FakeLoggerFactory(
        LogLevel minLogLevel = LogLevel.None,
        Dictionary<string, LogLevel>? minLogLevelPerCategory = null,
        bool logToConsole = true)
    {
        _minLogLevel = minLogLevel;
        _minLogLevelPerCategory = minLogLevelPerCategory;
        _logToConsole = logToConsole;
    }

    /// <summary>Gets the collection of logs.</summary>
    public IEnumerable<FakeLoggerLog> Logs => _logs;

    /// <inheritdoc />
    public void Dispose()
    {
        // No resources to dispose
    }

    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName)
    {
        return new FakeLogger(this, categoryName);
    }

    /// <inheritdoc />
    public void AddProvider(ILoggerProvider provider)
    {
        // No providers to add
    }

    /// <summary>Creates a new <see cref="ILogger" /> instance.</summary>
    public ILogger<TCategory> CreateLogger<TCategory>()
    {
        return new FakeLogger<TCategory>(this);
    }

    /// <summary>Logs a message with the specified details.</summary>
    /// <typeparam name="TState">The type of the state object.</typeparam>
    /// <param name="categoryName">The category name for the log.</param>
    /// <param name="logLevel">The log level.</param>
    /// <param name="eventId">The event ID.</param>
    /// <param name="state">The state object.</param>
    /// <param name="exception">The exception associated with the log, if any.</param>
    /// <param name="formatter">The function to create a message string.</param>
    public void Log<TState>(
        string? categoryName,
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(categoryName, logLevel))
        {
            return;
        }

        FakeLoggerLog<TState> log = new(categoryName, logLevel, eventId, state, exception, formatter);
        _logs.Enqueue(log);

        if (_logToConsole)
        {
            Console.WriteLine($"[{log.LogLevel}] {log.CategoryName}: {log.Formatter(log.State, log.Exception)}");
        }
    }

    /// <summary>Determines whether the specified log level is enabled.</summary>
    /// <param name="categoryName">The category name for the logger.</param>
    /// <param name="logLevel">The log level to check.</param>
    /// <returns>True if the log level is enabled; otherwise, false.</returns>
    public bool IsEnabled(string? categoryName, LogLevel logLevel)
    {
        if (_minLogLevelPerCategory != null &&
            categoryName != null &&
            _minLogLevelPerCategory.TryGetValue(categoryName, out LogLevel minLogLevel))
        {
            if (logLevel < minLogLevel)
            {
                return false;
            }
        }
        else if (logLevel < _minLogLevel)
        {
            return false;
        }

        return true;
    }
}
