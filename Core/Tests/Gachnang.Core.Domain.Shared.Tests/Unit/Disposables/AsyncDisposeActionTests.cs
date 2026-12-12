using Gachnang.Core.Disposables;

#pragma warning disable CS1998 // Async method lacks 'await' operators and will run synchronously

namespace Gachnang.Core.Unit.Disposables;

/// <summary>Tests for <see cref="AsyncDisposeAction" />.</summary>
public class AsyncDisposeActionTests
{
    /// <summary>Tests if <see cref="AsyncDisposeAction.DisposeAsync" /> method calls the action.</summary>
    [Fact(DisplayName = "DisposeAsync_Should_Invoke_Action")]
    public async Task DisposeAsync_Should_Invoke_Action_Async()
    {
        // Arrange
        bool actionInvoked = false;
        AsyncDisposeAction disposeAction = new(() =>
        {
            actionInvoked = true;
            return ValueTask.CompletedTask;
        });

        // Act
        await disposeAction.DisposeAsync();

        // Assert
        Assert.True(actionInvoked);
    }

    /// <summary>Tests if <see cref="AsyncDisposeAction.DisposeAsync" /> does not throw when action is null.</summary>
    [Fact(DisplayName = "DisposeAsync_Should_Not_Throw_When_Action_Is_Null")]
    public async Task DisposeAsync_Should_Not_Throw_When_Action_Is_Null()
    {
        // Arrange
        AsyncDisposeAction disposeAction = new();

        // Act & Assert
        try { await disposeAction.DisposeAsync(); }
        catch { Assert.Fail("Should not throw"); }
    }

    /// <summary>
    ///     Tests if <see cref="AsyncDisposeAction.DisposeAsync" /> does not throw when using
    ///     <see cref="AsyncDisposeAction.Empty" />.
    /// </summary>
    [Fact(DisplayName = "DisposeAsync_Should_Not_Throw_When_Empty")]
    public async Task DisposeAsync_Should_Not_Throw_When_Empty()
    {
        // Arrange
        AsyncDisposeAction disposeAction = AsyncDisposeAction.Empty;

        // Act & Assert
        try { await disposeAction.DisposeAsync(); }
        catch { Assert.Fail("Should not throw"); }
    }

    /// <summary>Tests if <see cref="AsyncDisposeAction{T}.DisposeAsync" /> method calls the action with one parameter.</summary>
    [Fact(DisplayName = "DisposeAsync_With_Parameter_Should_Invoke_Action")]
    public async Task DisposeAsync_With_Parameter_Should_Invoke_Action_Async()
    {
        // Arrange
        bool actionInvoked = false;

        const int parameter = 42;

        AsyncDisposeAction<int> disposeAction = new(
            async p =>
            {
                actionInvoked = true;

                Assert.Equal(parameter, p);
            },
            42);

        // Act
        await disposeAction.DisposeAsync();

        // Assert
        Assert.True(actionInvoked);
    }

    /// <summary>Tests if <see cref="AsyncDisposeAction{T1, T2}.DisposeAsync" /> method calls the action with two parameters.</summary>
    [Fact(DisplayName = "DisposeAsync_With_Two_Parameters_Should_Invoke_Action")]
    public async Task DisposeAsync_With_Two_Parameters_Should_Invoke_Action_Async()
    {
        // Arrange
        bool actionInvoked = false;

        const int parameter1 = 42;
        const string parameter2 = "test";

        AsyncDisposeAction<int, string> disposeAction = new(
            async (p1, p2) =>
            {
                actionInvoked = true;

                Assert.Equal(parameter1, p1);
                Assert.Equal(parameter2, p2);
            },
            parameter1,
            parameter2);

        // Act
        await disposeAction.DisposeAsync();

        // Assert
        Assert.True(actionInvoked);
    }

    /// <summary>Tests if <see cref="AsyncDisposeAction{T1, T2}.DisposeAsync" /> method calls the action with three parameters.</summary>
    [Fact(DisplayName = "DisposeAsync_With_Three_Parameters_Should_Invoke_Action")]
    public async Task DisposeAsync_With_Three_Parameters_Should_Invoke_Action_Async()
    {
        // Arrange
        bool actionInvoked = false;

        const int parameter1 = 42;
        const string parameter2 = "test";
        const bool parameter3 = true;

        AsyncDisposeAction<int, string, bool> disposeAction = new(
            async (p1, p2, p3) =>
            {
                actionInvoked = true;

                Assert.Equal(parameter1, p1);
                Assert.Equal(parameter2, p2);
                Assert.Equal(parameter3, p3);
            },
            parameter1,
            parameter2,
            parameter3);

        // Act
        await disposeAction.DisposeAsync();

        // Assert
        Assert.True(actionInvoked);
    }
}
