using Microsoft.EntityFrameworkCore.ChangeTracking;

// ReSharper disable OutParameterValueIsAlwaysDiscarded.Global Reason: Core-Library
// ReSharper disable MemberCanBePrivate.Global Reason: Core-Library

namespace Gachnang.Core.Extensions;

/// <summary>Extensions for EntityEntry.</summary>
public static class EntityEntryExtensions
{
    /// <summary>
    ///     Gets a value indicating whether the entity is modified based on the current value.
    ///     <para>
    ///         The Property <see cref="MemberEntry.IsModified" /> is not reliable because it is not updated when the value
    ///         is set to the same value. Made for non-navigation properties, could work for navigation properties too.
    ///     </para>
    /// </summary>
    /// <param name="memberEntry">The member entry.</param>
    public static bool GetIsModifiedBasedOnValue(this MemberEntry memberEntry)
    {
        return memberEntry.IsModified && memberEntry.GetIsModifiedBasedOnValue(out _, out _);
    }

    /// <summary>
    ///     Gets a value indicating whether the entity is modified based on the current value.
    ///     <para>
    ///         The Property <see cref="MemberEntry.IsModified" /> is not reliable because it is not updated when the value
    ///         is set to the same value. Made for non-navigation properties, could work for navigation properties too.
    ///     </para>
    /// </summary>
    /// <param name="memberEntry">The member entry.</param>
    /// <param name="currentValue">The current value of the member.</param>
    /// <param name="originalValue">The original value of the member.</param>
    public static bool GetIsModifiedBasedOnValue(
        this MemberEntry memberEntry,
        out object? currentValue,
        out object? originalValue)
    {
        currentValue = memberEntry.CurrentValue;
        originalValue = memberEntry.EntityEntry.OriginalValues[memberEntry.Metadata.Name];

        return !Equals(currentValue, originalValue);
    }
}
