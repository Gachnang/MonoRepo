using Gachnang.Core.Disposables;

namespace Gachnang.Core.Unit.Disposables;

/// <summary>Tests for <see cref="DisposeAction" />.</summary>
public class DisposeActionTests
{
    /// <summary>Tests if <see cref="DisposeAction.Dispose" /> method calls the action.</summary>
    [Fact(DisplayName = "Dispose_Should_Invoke_Action")]
    public void Dispose_Should_Invoke_Action()
    {
        // Arrange
        bool actionInvoked = false;
        DisposeAction disposeAction = new(Action);

        // Act
        disposeAction.Dispose();

        // Assert
        Assert.True(actionInvoked);
        return;

        void Action()
        {
            actionInvoked = true;
        }
    }

    /// <summary>Tests if <see cref="DisposeAction.Dispose" /> does not throw when action is null.</summary>
    [Fact(DisplayName = "Dispose_Should_Not_Throw_When_Action_Is_Null")]
    public void Dispose_Should_Not_Throw_When_Action_Is_Null()
    {
        // Arrange
        DisposeAction disposeAction = new();

        // Act & Assert
        try { disposeAction.Dispose(); }
        catch { Assert.Fail("Should not throw"); }
    }

    /// <summary>
    ///     Tests if <see cref="DisposeAction.Dispose" /> does not throw when using
    ///     <see cref="DisposeAction.Empty" />.
    /// </summary>
    [Fact(DisplayName = "DisposeAsync_Should_Not_Throw_When_Empty")]
    public void DisposeAsync_Should_Not_Throw_When_Empty()
    {
        // Arrange
        DisposeAction disposeAction = DisposeAction.Empty;

        // Act & Assert
        try { disposeAction.Dispose(); }
        catch { Assert.Fail("Should not throw"); }
    }

    /// <summary>Tests if <see cref="DisposeAction{T}.Dispose" /> method calls the action with one parameter.</summary>
    [Fact(DisplayName = "Dispose_With_Parameter_Should_Invoke_Action")]
    public void Dispose_With_Parameter_Should_Invoke_Action()
    {
        // Arrange
        bool actionInvoked = false;

        const int parameter = 42;

        DisposeAction<int> disposeAction = new(Action, parameter);

        // Act
        disposeAction.Dispose();

        // Assert
        Assert.True(actionInvoked);
        return;

        void Action(int p)
        {
            actionInvoked = true;
            Assert.Equal(parameter, p);
        }
    }

    /// <summary>Tests if <see cref="DisposeAction{T1, T2}.Dispose" /> method calls the action with two parameters.</summary>
    [Fact(DisplayName = "Dispose_With_Two_Parameters_Should_Invoke_Action")]
    public void Dispose_With_Two_Parameters_Should_Invoke_Action()
    {
        // Arrange
        bool actionInvoked = false;

        const int parameter1 = 42;
        const string parameter2 = "test";

        DisposeAction<int, string> disposeAction = new(Action, parameter1, parameter2);

        // Act
        disposeAction.Dispose();

        // Assert
        Assert.True(actionInvoked);
        return;

        void Action(int p1, string p2)
        {
            actionInvoked = true;
            Assert.Equal(parameter1, p1);
            Assert.Equal(parameter2, p2);
        }
    }

    /// <summary>Tests if <see cref="DisposeAction{T1, T2, T3}.Dispose" /> method calls the action with three parameters.</summary>
    [Fact(DisplayName = "DisposeAsync_With_Three_Parameters_Should_Invoke_Action")]
    public void DisposeAsync_With_Three_Parameters_Should_Invoke_Action()
    {
        // Arrange
        bool actionInvoked = false;

        const int parameter1 = 42;
        const string parameter2 = "test";
        const bool parameter3 = true;

        DisposeAction<int, string, bool> disposeAction = new(Action, parameter1, parameter2, parameter3);

        // Act
        disposeAction.Dispose();

        // Assert
        Assert.True(actionInvoked);
        return;

        void Action(int p1, string p2, bool p3)
        {
            actionInvoked = true;
            Assert.Equal(parameter1, p1);
            Assert.Equal(parameter2, p2);
            Assert.Equal(parameter3, p3);
        }
    }
}