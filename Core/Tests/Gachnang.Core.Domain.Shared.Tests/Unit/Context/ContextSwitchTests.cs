using Gachnang.Core.Context;

namespace Gachnang.Core.Unit.Context;

/// <summary>Tests for <see cref="IContextSwitch" />.</summary>
public class ContextSwitchTests
{
    /// <summary>Tests the <see cref="IContextSwitch.Enable" /> method with a switch that is initially disabled.</summary>
    [Fact(DisplayName = "Enable_EnablesSwitch")]
    public void Enable_EnablesSwitch()
    {
        // Arrange
        ContextSwitch<ContextSwitchTests> @switch = new(false);

        // Act
        using IDisposable disposable = @switch.Enable();

        // Assert
        Assert.True(@switch.IsEnabled);
        Assert.False(@switch.InitialState);
        Assert.Equal(nameof(ContextSwitchTests), @switch.ContextSwitchName);
    }

    /// <summary>
    ///     Tests the <see cref="IContextSwitch.Enable" /> method with a switch that is initially disabled and back to
    ///     previous.
    /// </summary>
    [Fact(DisplayName = "Enable_EnablesSwitch_AndBackToPrevious")]
    public void Enable_EnablesSwitch_AndBackToPrevious()
    {
        // Arrange
        ContextSwitch<ContextSwitchTests> @switch = new(false);

        // Act
        bool previous = @switch.IsEnabled;
        using (@switch.Enable())
        {
            // Assert
            Assert.True(@switch.IsEnabled);
            using (@switch.Enable())
            {
                Assert.True(@switch.IsEnabled);
            }
        }

        // Assert
        Assert.Equal(previous, @switch.IsEnabled);
        Assert.False(@switch.InitialState);
        Assert.Equal(nameof(ContextSwitchTests), @switch.ContextSwitchName);
    }

    /// <summary>Tests the <see cref="IContextSwitch.Disable" /> method with a switch that is initially enabled.</summary>
    [Fact(DisplayName = "Disable_DisablesSwitch")]
    public void Disable_DisablesSwitch()
    {
        // Arrange
        ContextSwitch<ContextSwitchTests> @switch = new(true);

        // Act
        using IDisposable disposable = @switch.Disable();

        // Assert
        Assert.False(@switch.IsEnabled);
        Assert.True(@switch.InitialState);
        Assert.Equal(nameof(ContextSwitchTests), @switch.ContextSwitchName);
    }

    /// <summary>
    ///     Tests the <see cref="IContextSwitch.Disable" /> method with a switch that is initially enabled and back to
    ///     previous.
    /// </summary>
    [Fact(DisplayName = "Disable_DisablesSwitch_AndBackToPrevious")]
    public void Disable_DisablesSwitch_AndBackToPrevious()
    {
        // Arrange
        ContextSwitch<ContextSwitchTests> @switch = new(true);

        // Act
        bool previous = @switch.IsEnabled;
        using (@switch.Disable())
        {
            // Assert
            Assert.False(@switch.IsEnabled);
            using (@switch.Disable())
            {
                Assert.False(@switch.IsEnabled);
            }
        }

        // Assert
        Assert.Equal(previous, @switch.IsEnabled);
        Assert.True(@switch.InitialState);
        Assert.Equal(nameof(ContextSwitchTests), @switch.ContextSwitchName);
    }

    /// <summary>Tests the initial value when it is <see langword="true" />.</summary>
    [Fact(DisplayName = "IsEnabled_ReturnsTrue_WhenInitial_IsTrue")]
    public void IsEnabled_ReturnsTrue_WhenInitial_IsTrue()
    {
        // Arrange
        ContextSwitch<ContextSwitchTests> @switch = new(true);

        // Assert
        Assert.True(@switch.IsEnabled);
        Assert.True(@switch.InitialState);
        Assert.Equal(nameof(ContextSwitchTests), @switch.ContextSwitchName);
    }

    /// <summary>Tests the initial value when it is <see langword="false" />.</summary>
    [Fact(DisplayName = "IsEnabled_ReturnsFalse_WhenInitial_IsFalse")]
    public void IsEnabled_ReturnsFalse_WhenInitial_IsFalse()
    {
        // Arrange
        ContextSwitch<ContextSwitchTests> @switch = new(false);

        // Assert
        Assert.False(@switch.IsEnabled);
        Assert.False(@switch.InitialState);
        Assert.Equal(nameof(ContextSwitchTests), @switch.ContextSwitchName);
    }

    /// <summary>Tests the <see cref="IContextSwitch" /> with multiple enables and disables.</summary>
    [Fact(DisplayName = "Change_Should_ChangeCurrentValue_WithMultiple")]
    public async Task Change_Should_ChangeCurrentValue_WithMultiple_Async()
    {
        // Arrange
        ContextSwitch<ContextSwitchTests> @switch = new(false);

        Task[] tasks = Enumerable
            .Range(1, 10)
            .Select(i => Task.Run(async () =>
            {
                using (i % 2 == 0 ? @switch.Enable() : @switch.Disable())
                {
                    Assert.Equal(i % 2 == 0, @switch.IsEnabled);
                    using (i % 2 == 1 ? @switch.Enable() : @switch.Disable())
                    {
                        await Task.Delay(1);
                        Assert.Equal(i % 2 == 1, @switch.IsEnabled);
                    }

                    Assert.Equal(i % 2 == 0, @switch.IsEnabled);
                }
            }))
            .ToArray();

        // Act
        await Task.WhenAll(tasks);

        // Assert
        Assert.False(@switch.InitialState);
        Assert.Equal(nameof(ContextSwitchTests), @switch.ContextSwitchName);
    }
}
