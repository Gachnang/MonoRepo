using Gachnang.Core.Context;

namespace Gachnang.Core.Unit.Context;

/// <summary>Tests for <see cref="ContextValue{TValue}" />.</summary>
public class ContextValueTests
{
    /// <summary>Tests changing the current value.</summary>
    [Fact(DisplayName = "Change_Should_ChangeCurrentValue")]
    public void Change_Should_ChangeCurrentValue()
    {
        // Arrange
        ContextValue<string?> currentValue = new(null);

        // Act
        using (currentValue.Change("new value"))
        {
            // Assert
            Assert.Equal("new value", currentValue.Current);
        }

        // Assert
        Assert.Null(currentValue.Current);
        Assert.Null(currentValue.InitialState);
        Assert.Equal(nameof(String), currentValue.ContextValueName);
    }

    /// <summary>Tests changing the current value and back to the previous value.</summary>
    [Fact(DisplayName = "Change_Should_ChangeCurrentValue_AndBackToPrevious")]
    public void Change_Should_ChangeCurrentValue_AndBackToPrevious()
    {
        // Arrange
        ContextValue<string?> currentValue = new(null);

        // Assert
        Assert.Null(currentValue.Current);

        // Act
        using (currentValue.Change("new value 1"))
        {
            // Assert
            Assert.Equal("new value 1", currentValue.Current);

            // Act
            using (currentValue.Change("new value 2"))
            {
                // Assert
                Assert.Equal("new value 2", currentValue.Current);
            }

            // Assert
            Assert.Equal("new value 1", currentValue.Current);
        }

        // Assert
        Assert.Null(currentValue.Current);
        Assert.Null(currentValue.InitialState);
        Assert.Equal(nameof(String), currentValue.ContextValueName);
    }

    /// <summary>Tests changing the current value within async operation.</summary>
    [Fact(DisplayName = "Change_Should_ChangeCurrentValue_Async")]
    public async Task Change_Should_ChangeCurrentValue_Async()
    {
        // Arrange
        ContextValue<string?> currentValue = new(null);

        // Act
        using (currentValue.Change("new value"))
        {
            await Task.Delay(1); // simulate async operation

            // Assert
            Assert.Equal("new value", currentValue.Current);
        }

        // Assert
        Assert.Null(currentValue.Current);
        Assert.Null(currentValue.InitialState);
        Assert.Equal(nameof(String), currentValue.ContextValueName);
    }

    /// <summary>Tests changing the current value and back to the previous value within async operation.</summary>
    [Fact(DisplayName = "Change_Should_ChangeCurrentValue_AndBackToPrevious_Async")]
    public async Task Change_Should_ChangeCurrentValue_AndBackToPrevious_Async()
    {
        // Arrange
        ContextValue<string?> currentValue = new(null);

        // Assert
        Assert.Null(currentValue.Current);

        // Act
        using (currentValue.Change("new value 1"))
        {
            await Task.Delay(1); // simulate async operation

            // Assert
            Assert.Equal("new value 1", currentValue.Current);

            // Act
            using (currentValue.Change("new value 2"))
            {
                await Task.Delay(1); // simulate async operation

                // Assert
                Assert.Equal("new value 2", currentValue.Current);
            }

            // Assert
            Assert.Equal("new value 1", currentValue.Current);
        }

        // Assert
        Assert.Null(currentValue.Current);
        Assert.Null(currentValue.InitialState);
        Assert.Equal(nameof(String), currentValue.ContextValueName);
    }

    /// <summary>Tests changing the current value with multiple changes.</summary>
    [Fact(DisplayName = "Change_Should_ChangeCurrentValue_WithMultiple")]
    public async Task Change_Should_ChangeCurrentValue_WithMultiple_Async()
    {
        // Arrange
        ContextValue<int> currentValue = new(0);

        Task[] tasks = Enumerable
            .Range(1, 10)
            .Select(i => Task.Run(() =>
            {
                // Assert
                Assert.Equal(0, currentValue.Current);
                using (currentValue.Change(i))
                {
                    Assert.Equal(i, currentValue.Current);
                }
            }))
            .ToArray();

        // Act
        await Task.WhenAll(tasks);

        // Assert
        Assert.Equal(nameof(Int32), currentValue.ContextValueName);
    }
}
