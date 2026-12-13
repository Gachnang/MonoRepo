using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Gachnang.Core.Extensions;

/// <summary>Defines extension methods for <see cref="object" />.</summary>
public static class ObjectExtensions
{
    /// <summary>
    ///     Holds weak references to objects.
    ///     <para>
    ///         Because the table works with references to other objects, it is thread safe and does not expose information
    ///         to other threads who not also have access to the referenced object.
    ///     </para>
    /// </summary>
    private static readonly ConditionalWeakTable<object, ConcurrentDictionary<string, object>>
        ServiceCollectionWeakReference = new();

    /// <summary>
    ///     Sets a weak reference value to the object.
    ///     <para>
    ///         A weak reference is a reference that does not prevent the garbage collector from collecting an object. The
    ///         value gets collected when the object is not used anymore.
    ///     </para>
    ///     <para>Allows to attach values to objects without the need to extend the class or wrap them into another class.</para>
    /// </summary>
    /// <param name="obj">The object to set the weak reference value to.</param>
    /// <param name="key">The key to set the weak reference value to.</param>
    /// <param name="value">
    ///     The value to set as a weak reference.
    ///     <para>When <see langword="null" />, the value gets removed from the object.</para>
    /// </param>
    public static void SetWeakReferenceValue(this object obj, string key, object? value)
    {
        ConcurrentDictionary<string, object> weakReference
            = ServiceCollectionWeakReference.GetValue(obj, _ => new(StringComparer.Ordinal));
        if (value == null)
        {
            weakReference.TryRemove(key, out _);
        }
        else
        {
            weakReference.AddOrUpdate(key, static (_, v) => v, static (_, _, v) => v, value);
        }
    }

    /// <summary>Gets the weak reference value from the object.</summary>
    /// <param name="obj">The object to get the weak reference value from.</param>
    /// <param name="key">The key to get the weak reference value from.</param>
    /// <returns>The weak reference value or <see langword="default" /> when not found.</returns>
    public static object? GetWeakReferenceValue(this object obj, string key)
    {
        return obj.TryGetWeakReferenceValue(key, out object? value) ? value : null;
    }

    /// <summary>Gets the weak reference value from the object.</summary>
    /// <typeparam name="TValue">The type of the value to get from the weak reference.</typeparam>
    /// <param name="obj">The object to get the weak reference value from.</param>
    /// <param name="key">The key to get the weak reference value from.</param>
    /// <returns>The weak reference value or <see langword="default" /> when not found.</returns>
    public static TValue? GetWeakReferenceValue<TValue>(this object obj, string key)
    {
        return obj.TryGetWeakReferenceValue(key, out TValue? value) ? value : default(TValue?);
    }

    /// <summary>Tries to get the weak reference value from the object.</summary>
    /// <param name="obj">The object to get the weak reference value from.</param>
    /// <param name="key">The key to get the weak reference value from.</param>
    /// <param name="value">
    ///     If the key is found, contains the value associated with the key upon method return. Otherwise,
    ///     contains <see langword="default" />.
    /// </param>
    /// <returns>Returns <see langword="true" /> if key was found, otherwise <see langword="false" />.</returns>
    public static bool TryGetWeakReferenceValue(this object obj, string key, [NotNullWhen(true)] out object? value)
    {
        value = null;
        return ServiceCollectionWeakReference.TryGetValue(
                obj,
                out ConcurrentDictionary<string, object>? weakReference) &&
            weakReference.TryGetValue(key, out value);
    }

    /// <summary>Tries to get the weak reference value from the object.</summary>
    /// <typeparam name="TValue">The type of the value to get from the weak reference.</typeparam>
    /// <param name="obj">The object to get the weak reference value from.</param>
    /// <param name="key">The key to get the weak reference value from.</param>
    /// <param name="value">
    ///     If the key is found and the type of the value is <typeparamref name="TValue" />, contains the value
    ///     associated with the key upon method return. Otherwise, contains <see langword="default" />.
    /// </param>
    /// <returns>Returns <see langword="true" /> if key was found, otherwise <see langword="false" />.</returns>
    public static bool TryGetWeakReferenceValue<TValue>(
        this object obj,
        string key,
        [NotNullWhen(true)] out TValue? value)
    {
        if (ServiceCollectionWeakReference.TryGetValue(obj, out ConcurrentDictionary<string, object>? weakReference) &&
            weakReference.TryGetValue(key, out object? objValue) &&
            objValue is TValue typedValue)
        {
            value = typedValue;
            return true;
        }

        value = default(TValue);
        return false;
    }
}
