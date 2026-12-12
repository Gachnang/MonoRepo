using System.Numerics;

namespace Gachnang.UrlShortener.Helpers;

/// <summary>Provides methods for encoding and decoding numbers and GUIDs to and from Base62 strings.</summary>
public static class Base62
{
    private const string Alphanumeric = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

    /// <summary>Encodes a number to a Base62 string.</summary>
    /// <typeparam name="T">The numeric type to encode.</typeparam>
    /// <param name="number">The number to encode.</param>
    public static string EncodeNumberToBase62<T>(T number)
        where T : INumber<T>
    {
        if (number < T.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(number), "Number must be positive.");
        }

        if (number == T.Zero)
        {
            return Alphanumeric[0].ToString();
        }

        Stack<char> result = new();
        T baseLength = T.CreateChecked(Alphanumeric.Length);

        while (number > T.Zero)
        {
            int remainder = int.CreateChecked(number % baseLength);
            result.Push(Alphanumeric[remainder]);
            number /= baseLength;
        }

        return new(result.ToArray());
    }

    /// <summary>Decodes a Base62 string to a number.</summary>
    /// <typeparam name="T">The numeric type to decode to.</typeparam>
    /// <param name="base62">The Base62 string to decode.</param>
    /// <exception cref="FormatException">Thrown when the Base62 string contains invalid characters.</exception>
    public static T DecodeBase62ToNumber<T>(string base62)
        where T : INumber<T>
    {
        T result = T.Zero;
        T baseLength = T.CreateChecked(Alphanumeric.Length);

        foreach (char c in base62)
        {
            int index = Alphanumeric.IndexOf(c, StringComparison.Ordinal);
            if (index < 0)
            {
                throw new FormatException($"Invalid Base62 character: '{c}'");
            }

            result = (result * baseLength) + T.CreateChecked(index);
        }

        return result;
    }
}
