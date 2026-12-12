namespace Gachnang.Core.Context;

/// <summary>Represents a switch from or for a context.</summary>
// ReSharper disable once UnusedTypeParameter
public interface IContextSwitch
{
    /// <summary>Checks if the switch is enabled.</summary>
    bool IsEnabled { get; }

    /// <summary>Gets the initial state of the switch.</summary>
    bool InitialState { get; }

    /// <summary>Enables the switch.</summary>
    /// <returns>A <see cref="IDisposable" /> who when disposed set the switch back to the previous ones.</returns>
    IDisposable Enable();

    /// <summary>Disables the switch.</summary>
    /// <returns>A <see cref="IDisposable" /> who when disposed set the switch back to the previous ones.</returns>
    IDisposable Disable();
}

/// <summary>Represents a switch from or for a context.</summary>
/// <typeparam name="TSwitch">The type of the switch.</typeparam>
// ReSharper disable once UnusedTypeParameter
#pragma warning disable S2326 // Unused type parameters should be removed - The type parameter is used in the implementing classes to determine the type of the switch.
public interface IContextSwitch<TSwitch> : IContextSwitch
    where TSwitch : class;
#pragma warning restore S2326
