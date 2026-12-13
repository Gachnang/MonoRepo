using Microsoft.Extensions.Logging;

// ReSharper disable MemberCanBePrivate.Global Reason: Core-Library

namespace Gachnang.Core.Logger;

/// <summary>A fake logger for testing purposes.</summary>
public class FakeLogger : ILogger
{
    /// <summary>Initializes a new instance of the <see cref="FakeLogger" /> class.</summary>
    /// <param name="fakeLoggerFactory">The factory that creates the fake logger.</param>
    /// <param name="categoryName">The category name for the logger.</param>
    public FakeLogger(FakeLoggerFactory fakeLoggerFactory, string? categoryName = null)
    {
        LoggerFactory = fakeLoggerFactory;
        CategoryName = categoryName;
    }

    /// <summary>Gets the category name for the logger.</summary>
    public string? CategoryName { get; }

    /// <summary>Gets the factory that creates the fake logger.</summary>
    public FakeLoggerFactory LoggerFactory { get; }

    /// <inheritdoc />
    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        LoggerFactory.Log(CategoryName, logLevel, eventId, state, exception, formatter);
    }

    /// <inheritdoc />
    public bool IsEnabled(LogLevel logLevel)
    {
        return LoggerFactory.IsEnabled(CategoryName, logLevel);
    }

    /// <inheritdoc />
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull
    {
        return null;
    }
}

/// <summary>A fake logger for testing purposes with a specific category type.</summary>
/// <typeparam name="T">The category type.</typeparam>
public class FakeLogger<T> : FakeLogger, ILogger<T>
{
    /// <summary>Initializes a new instance of the <see cref="FakeLogger{T}" /> class.</summary>
    /// <param name="fakeLoggerFactory">The factory that creates the fake logger.</param>
    public FakeLogger(FakeLoggerFactory fakeLoggerFactory) : base(fakeLoggerFactory, typeof(T).FullName) { }
}
