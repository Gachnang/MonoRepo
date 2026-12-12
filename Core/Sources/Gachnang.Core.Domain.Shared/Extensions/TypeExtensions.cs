using System.Runtime.CompilerServices;

namespace Gachnang.Core.Extensions;

/// <summary>Defines extension methods for <see cref="Type" />.</summary>
public static class TypeExtensions
{
    /// <summary>Gets value indicating if the type is nullable.</summary>
    /// <param name="type">The <see cref="Type" /> to test.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNullable(this Type type)
    {
        return type.IsClass || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>));
    }
}
